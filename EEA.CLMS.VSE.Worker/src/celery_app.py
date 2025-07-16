"""
Initialise Celery app and worker
"""

__author__ = "EEA"
__version__ = "0.1.0"

import functools
import hashlib
import _hashlib
import os
from pathlib import Path
import re
import shutil

from celery import Celery
from logzero import logger

from clms_vse.repo.clmsvse_repo import ClmsVseRepo

BROKER_CONNECTION_STRING = os.environ['BROKER_CONNECTION_STRING']
CELERY_QUEUE_NAME = os.environ['CELERY_QUEUE_NAME']
CLMS_VSE_WORKER_VERSIONS_DIR = os.environ['CLMS_VSE_WORKER_VERSIONS_DIR']
HASH_BUFFER_SIZE = 1024 ** 2


app = Celery(
    'clms_vse',
    broker=BROKER_CONNECTION_STRING,
    include=['tasks']
)

# Set celery queue name
app.conf.task_default_queue = CELERY_QUEUE_NAME

# Limit concurrency to one task, default is the number of CPUs/cores available
app.conf.worker_concurrency = 1

# Set maximum number of task per child to be one so the process is replaced by a new one after each task to avoid memory
# leak, see https://docs.celeryq.dev/en/v5.4.0/userguide/workers.html#max-tasks-per-child-setting
app.conf.worker_max_tasks_per_child = 1


def main():
    """ Initialise Celery app worker """
    logger.info("--- Initialise CLMS VSE Celery worker ---")

    # Create database repository and check connection
    logger.info("Getting database repository")
    clms_vse_repo = ClmsVseRepo()
    clms_vse_repo.check_database_connection()

    logger.info("Checking versions in folder and database are matching")
    check_versions_are_matching(clms_vse_repo, CLMS_VSE_WORKER_VERSIONS_DIR)

    logger.info("Creating new version if local version differs from latest version")
    local_version_folder = os.path.join(os.path.dirname(os.path.realpath(__file__)), 'clms_vse')
    create_new_version(clms_vse_repo, CLMS_VSE_WORKER_VERSIONS_DIR, local_version_folder)

    logger.info("Starting Celery worker")
    worker = app.Worker()
    worker.start()


def check_versions_are_matching(clms_vse_repo: ClmsVseRepo, version_folder: str):
    """
    Get versions from database and module folder and check if matching
    """
    # Get module versions and hash from CLMS VSE database
    database_versions = set(clms_vse_repo.get_module_versions())

    # Get module versions from version folder
    folder_versions = set(get_versions_from_folder(version_folder))

    # Check if versions are matching
    missing_from_db = folder_versions - database_versions
    missing_from_folder = database_versions - folder_versions
    error_message = ''
    if missing_from_db:
        error_message += f'Following versions are missing from the database: {sorted(missing_from_db)}\n'
    if missing_from_folder:
        error_message += f'Following versions are missing from the version folder: {sorted(missing_from_folder)}'
    if error_message:
        raise RuntimeError(error_message)


def get_versions_from_folder(version_folder: str) -> list[int]:
    """
    Get version numbers from list of folder names in the version folder
    """
    # Get name of all folders in the version folder
    folder_names = next(os.walk(version_folder))[1]

    # Filter out names not following the version pattern
    r = re.compile(r'v(\d+)')
    version_folder_names = filter(r.match, folder_names)

    # Extract version number from folder names
    folder_versions = sorted(int(r.search(s).group(1)) for s in version_folder_names)

    return folder_versions


def create_new_version(clms_vse_repo: ClmsVseRepo, version_folder: str, local_version_folder: str):
    """
    Create new version of module from local module if hash differs from latest version in database
    """
    # Get latest module hash and version
    logger.info("Getting latest version from database")
    latest_version, latest_hash = clms_vse_repo.get_module_latest_version()

    # Calculate hash for current version of the module
    logger.info("Getting hash of local module")
    local_hash = update_hash_from_directory(local_version_folder, hashlib.md5()).hexdigest()

    # Check current hash matches latest hash
    if local_hash == latest_hash:
        logger.info("Local version matches latest version")
        return

    # Versions don't match, create new version
    if latest_version is None:
        # Initialise first version
        new_version = 1
    else:
        new_version = latest_version + 1

    # Copy current version to new version folder
    new_version_dir = os.path.join(version_folder, f'v{new_version}')
    logger.info("Adding new version of the module to the folder: %s", new_version_dir)
    module_folder = os.path.join(new_version_dir, os.path.basename(local_version_folder))
    shutil.copytree(local_version_folder, module_folder)

    # Add record to database
    clms_vse_repo.insert_new_module_version(new_version, local_hash)


def update_hash_from_directory(directory: str | Path, hash_object: _hashlib.HASH):
    """
    Update hash from directory content
    See: https://stackoverflow.com/a/54477583
    """
    # NOTE: sorting with lower case otherwise order is not the same between Windows and Linux
    for path in sorted(Path(directory).iterdir(), key=lambda p: str(p).lower()):
        hash_object.update(path.name.encode())
        if path.is_file():
            hash_object = update_hash_from_file(path, hash_object)
        elif path.is_dir():
            hash_object = update_hash_from_directory(path, hash_object)

    return hash_object


def update_hash_from_file(filename: Path, hash_object: _hashlib.HASH):
    """
    Update hash from file content
    """
    with open(str(filename), 'rb') as f:
        for buf in iter(functools.partial(f.read, HASH_BUFFER_SIZE), b''):
            hash_object.update(buf)
    return hash_object


if __name__ == '__main__':
    try:
        main()
    except Exception as e:
        logger.exception(e)
