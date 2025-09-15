"""
Define Celery worker task
"""
import datetime
import importlib
import os
import sys

from logzero import logger

from celery_app import app, CLMS_VSE_WORKER_VERSIONS_DIR
from clms_vse.repo.activity_type import ActivityType
from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.repo.status import Status
from clms_vse.validation.clms_vse_exception import ClmsVseException

FINAL_TASK_NAME = 'job_finalisation'  # Last task, only purposed to set the job to completed or failed


@app.task(bind=True)
def run_validation(self, version: int, validation_task_name: str, job_id: int, step_id: int, **kwargs):
    """
    Single Celery task calling specified validation task from given version of the module
    """
    try:
        # Create database repository and check connection
        logger.info("Getting database repository")
        clms_vse_repo = ClmsVseRepo()
        clms_vse_repo.check_database_connection()

        import_module_and_process_task(clms_vse_repo, job_id, step_id, validation_task_name, version, kwargs)

    except ConnectionError as e:
        # Retry only when database connection is failing
        # NOTE: Celery Task has a default max number of retries of 3, the next retry after that raises
        #       MaxRetriesExceededError, see https://docs.celeryq.dev/en/stable/userguide/tasks.html#id0
        logger.info("Retry running task because of database connection error")
        raise self.retry(exc=e)

    except Exception as e:
        # Get error message
        # NOTE: Check the exception's __name__ instead of using isinstance() because the versioned modules 
        #       load a copied version of the exception class, which makes Python think it's a different type 
        #       even though the code is the same.
        if type(e).__name__ == 'ClmsVseException':
            comment = str(e)
        else:
            comment = "An unexpected error occurred when processing the task, please contact the support team"

        # Update step and job status to failed
        handle_step_failure(clms_vse_repo, job_id, step_id, comment)
        raise


def import_module_and_process_task(clms_vse_repo: ClmsVseRepo, job_id: int, step_id: int, validation_task_name: str,
                                   version: int, kwargs):
    """
    Import module for given version and run specified task. Job and step status updated in database to communicate on
    progress.
    """
    # Get job status
    job_status = clms_vse_repo.get_job_status(job_id)

    # Check if step is final
    if validation_task_name == FINAL_TASK_NAME:
        handle_job_finalisation(clms_vse_repo, job_id, job_status)
        return

    if job_status == Status.Aborted:
        # Skip step as job failed
        logger.info("Setting step as skipped as job has been aborted")
        step_datetime = datetime.datetime.now()
        clms_vse_repo.update_step_status(step_id, Status.Skipped, started_at=step_datetime, ended_at=step_datetime)
        clms_vse_repo.insert_step_activity(step_id, ActivityType.JobStepSkipped,
                                           'Skipping step due to job being aborted')
        return

    elif job_status == Status.Failed:
        # Skip step as job failed
        logger.info("Setting step as skipped as job has failed")
        step_datetime = datetime.datetime.now()
        clms_vse_repo.update_step_status(step_id, Status.Skipped, started_at=step_datetime, ended_at=step_datetime)
        clms_vse_repo.insert_step_activity(step_id, ActivityType.JobStepSkipped,
                                           'Skipping step due to previous failure')
        return

    elif job_status == Status.Pending:
        # Update job status to started
        logger.info("Setting job as started")
        clms_vse_repo.update_job_status(job_id, Status.Started)
        clms_vse_repo.insert_job_activity(job_id, ActivityType.JobStarted)

    # Update step status
    logger.info("Setting step as started")
    clms_vse_repo.update_step_status(step_id, Status.Started, started_at=datetime.datetime.now())
    clms_vse_repo.insert_step_activity(step_id, ActivityType.JobStepStarted)

    # Check version folder exists
    version_folder = os.path.join(CLMS_VSE_WORKER_VERSIONS_DIR, f'v{version}')
    if not os.path.isdir(version_folder):
        raise ClmsVseException(f"Version folder does not exist: {version_folder}")

    # Clear previously loaded clms_vse modules
    # NOTE: Python is not reloading cached modules even when changing sys path and calling import module
    modules_to_pop = [m for m in sys.modules if 'clms_vse' in m]
    for m in modules_to_pop:
        sys.modules.pop(m)

    # Import validation module for specified version
    # NOTE: Path to the clms_vse package of the correct version must be inserted at first position,
    #       otherwise imports will continue to be made on the local folder within the versioned folder
    sys.path.insert(0, version_folder)
    try:
        validation_task = importlib.import_module(f'clms_vse.{validation_task_name}')
    except ModuleNotFoundError as e:
        raise ClmsVseException(str(e))
    finally:
        # Remove from syspath to avoid filling it with a path for each task called
        # NOTE: This needs to occur even when raising error as Celery worker continues to run
        sys.path.pop(0)

    # Run validation task
    logger.info(f"Running %s for version %s", validation_task_name, version)
    is_complete, comment = validation_task.main(job_id=job_id, step_id=step_id, **kwargs)

    # Update step status depending on task return value
    if is_complete:
        logger.info("Setting step as complete")
        clms_vse_repo.update_step_status(step_id, Status.Complete, ended_at=datetime.datetime.now())
        clms_vse_repo.insert_step_activity(step_id, ActivityType.JobStepComplete, comment)
    else:
        logger.info("Setting step as skipped")
        clms_vse_repo.update_step_status(step_id, Status.Skipped, ended_at=datetime.datetime.now())
        clms_vse_repo.insert_step_activity(step_id, ActivityType.JobStepSkipped, comment)


def handle_job_finalisation(clms_vse_repo: ClmsVseRepo, job_id: int, job_status: Status):
    """
    Update job status to failed if at least a step failed, otherwise set to complete
    """
    # Check for any failed step
    has_failed_step = clms_vse_repo.check_for_any_failed_step(job_id)

    if has_failed_step and not job_status == Status.Failed:
        # Set job status to failed
        logger.info("Setting job as failed")
        clms_vse_repo.update_job_status(job_id, Status.Failed)
        clms_vse_repo.insert_job_activity(job_id, ActivityType.JobFailed)

    elif not has_failed_step and not job_status == Status.Aborted:
        # Set job status to complete
        logger.info("Setting job as complete")
        clms_vse_repo.update_job_status(job_id, Status.Complete)
        clms_vse_repo.insert_job_activity(job_id, ActivityType.JobComplete)


def handle_step_failure(clms_vse_repo: ClmsVseRepo, job_id: int, step_id: int, comment: str):
    """
    Update step status and job status if needed in case of step failure
    """
    logger.info("Setting step as failed")
    clms_vse_repo.update_step_status(step_id, Status.Failed, ended_at=datetime.datetime.now())
    clms_vse_repo.insert_step_activity(step_id, ActivityType.JobStepFailed, comment)

    # Check if step is set to make the whole job fail on failure
    fails_job_on_error = clms_vse_repo.get_step_fail_job_on_error(step_id)
    if fails_job_on_error:
        # Failing whole job
        logger.info("Setting job as failed")
        clms_vse_repo.update_job_status(job_id, Status.Failed)
        clms_vse_repo.insert_job_activity(job_id, ActivityType.JobFailed)
