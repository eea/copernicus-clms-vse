import hashlib

import pandas as pd
import pytest

from celery_app import (
    check_versions_are_matching,
    create_new_version,
    get_versions_from_folder,
    update_hash_from_file,
    update_hash_from_directory
)
from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from logzero import logger


class TestCheckVersionsAreMatching:
    test_matching = (
        [],
        [1],
        [1, 3, 4]
    )

    @pytest.mark.parametrize('version_list', test_matching)
    def test_no_error_if_versions_are_matching(self, monkeypatch, tmp_path, version_list):
        def mock_get_module_versions(*args):
            return pd.Series(version_list)

        monkeypatch.setattr(ClmsVseRepo, 'get_module_versions', mock_get_module_versions)

        # Create version folders in temporary folder
        for vf in version_list:
            (tmp_path / f'v{vf}').mkdir()

        clms_vse_repo = ClmsVseRepo()

        check_versions_are_matching(clms_vse_repo, tmp_path)

    test_db_missing = (
        ([1], [1]),
        ([1, 2, 3], [3]),
        ([1, 2, 3, 4], [2, 3])
    )

    @pytest.mark.parametrize('version_list, missing_from_db', test_db_missing)
    def test_raises_runtime_error_if_versions_missing_from_database(self, version_list, missing_from_db, tmp_path,
                                                                    monkeypatch):
        def mock_get_module_versions(*args):
            db_versions = [v for v in version_list if v not in missing_from_db]
            return pd.Series(db_versions)

        monkeypatch.setattr(ClmsVseRepo, 'get_module_versions', mock_get_module_versions)

        # Create version folders in temporary folder
        for vf in version_list:
            (tmp_path / f'v{vf}').mkdir()

        clms_vse_repo = ClmsVseRepo()

        with pytest.raises(RuntimeError) as e:
            check_versions_are_matching(clms_vse_repo, tmp_path)

        assert f'Following versions are missing from the database: {missing_from_db}' in str(e.value)

    test_folder_missing = (
        ([1], [1]),
        ([1, 2, 3], [3]),
        ([1, 2, 3, 4], [2, 3])
    )

    @pytest.mark.parametrize('version_list, missing_from_folder', test_db_missing)
    def test_raises_runtime_error_if_versions_missing_from_folder(self, version_list, missing_from_folder, tmp_path,
                                                                  monkeypatch):
        def mock_get_module_versions(*args):
            return pd.Series(version_list)

        monkeypatch.setattr(ClmsVseRepo, 'get_module_versions', mock_get_module_versions)

        # Create version folders in temporary folder
        for vf in version_list:
            if vf not in missing_from_folder:
                (tmp_path / f'v{vf}').mkdir()

        clms_vse_repo = ClmsVseRepo()

        with pytest.raises(RuntimeError) as e:
            check_versions_are_matching(clms_vse_repo, tmp_path)

        assert f'Following versions are missing from the version folder: {missing_from_folder}' in str(e.value)

    test_both_missing = (
        ([1, 2], [2, 3], [3], [1]),
        ([1, 2, 5], [2, 3, 1, 0], [0, 3], [5]),
        ([1], [3], [3], [1]),
    )

    @pytest.mark.parametrize('db_versions, folder_versions, missing_from_db, missing_from_folder', test_both_missing)
    def test_raises_runtime_error_if_versions_missing_from_database_and_folder(self, db_versions, folder_versions,
                                                                               missing_from_db, missing_from_folder,
                                                                               tmp_path, monkeypatch):
        def mock_get_module_versions(*args):
            return pd.Series(db_versions)

        monkeypatch.setattr(ClmsVseRepo, 'get_module_versions', mock_get_module_versions)

        # Create version folders in temporary folder
        for v in folder_versions:
            (tmp_path / f'v{v}').mkdir()

        clms_vse_repo = ClmsVseRepo()

        with pytest.raises(RuntimeError) as e:
            check_versions_are_matching(clms_vse_repo, tmp_path)

        assert (f'Following versions are missing from the database: {missing_from_db}\n'
                f'Following versions are missing from the version folder: {missing_from_folder}') in str(e.value)


class TestGetVersionsFromFolder:
    test_data = (
        ([], []),
        (['v12'], [12]),
        (['v1', 'v2', 'v15'], [1, 2, 15]),
        (['abc', 'v1', 'z14', '31v'], [1])
    )

    @pytest.mark.parametrize('subfolders, expected_versions', test_data)
    def test_returns_correct_list_of_versions(self, subfolders, expected_versions, tmp_path):
        # Create version folders in temporary folder
        for subfolder in subfolders:
            (tmp_path / subfolder).mkdir()

        actual_versions = get_versions_from_folder(tmp_path)

        assert actual_versions == expected_versions


class TestCreateNewVersion:
    def test_does_not_create_new_version_if_local_and_latest_versions_have_same_hash(self, tmp_path, monkeypatch,
                                                                                     caplog):
        def mock_get_module_latest_version(*args):
            return pd.Series({
                'version': 2,
                'hash': 'e73e607ac7da9724987cbba6e47d954d'
            })

        monkeypatch.setattr(ClmsVseRepo, 'get_module_latest_version', mock_get_module_latest_version)

        mock_local_folder = tmp_path / 'module'
        mock_local_folder.mkdir()

        test_file = mock_local_folder / 'Hello World.txt'
        test_file.touch()

        clms_vse_repo = ClmsVseRepo()

        # Set propagate to True for caplog to record the logs
        logger.propagate = True

        create_new_version(clms_vse_repo, tmp_path, mock_local_folder)

        assert 'Local version matches latest version' in caplog.text

    def test_creates_new_version_if_no_previous_version_recorded(self, tmp_path, monkeypatch, caplog):
        def mock_get_module_latest_version(*args):
            return None, None

        monkeypatch.setattr(ClmsVseRepo, 'get_module_latest_version', mock_get_module_latest_version)

        mock_local_folder = tmp_path / 'module'
        mock_local_folder.mkdir()

        test_file = mock_local_folder / 'Hello World.txt'
        test_file.touch()

        def mock_insert_new_module_version(*args):
            return

        monkeypatch.setattr(ClmsVseRepo, 'insert_new_module_version', mock_insert_new_module_version)

        clms_vse_repo = ClmsVseRepo()

        # Set propagate to True for caplog to record the logs
        logger.propagate = True

        create_new_version(clms_vse_repo, tmp_path, mock_local_folder)

        expected_new_module = tmp_path / 'v1' / 'module'

        assert f'Adding new version of the module to the folder: {tmp_path / 'v1'}' in caplog.text
        assert expected_new_module.exists()
        assert (expected_new_module / 'Hello World.txt').exists()

    def test_creates_new_version_if_local_and_latest_versions_have_different_hash(self, tmp_path, monkeypatch, caplog):
        def mock_get_module_latest_version(*args):
            return pd.Series({
                'version': 2,
                'hash': '123abc'
            })

        monkeypatch.setattr(ClmsVseRepo, 'get_module_latest_version', mock_get_module_latest_version)

        mock_local_folder = tmp_path / 'module'
        mock_local_folder.mkdir()

        test_file = mock_local_folder / 'Hello World.txt'
        test_file.touch()

        def mock_insert_new_module_version(*args):
            return

        monkeypatch.setattr(ClmsVseRepo, 'insert_new_module_version', mock_insert_new_module_version)

        clms_vse_repo = ClmsVseRepo()

        # Set propagate to True for caplog to record the logs
        logger.propagate = True

        create_new_version(clms_vse_repo, tmp_path, mock_local_folder)

        expected_new_module = tmp_path / 'v3' / 'module'

        assert f'Adding new version of the module to the folder: {tmp_path / 'v3'}' in caplog.text
        assert expected_new_module.exists()
        assert (expected_new_module / 'Hello World.txt').exists()


class TestUpdateHashFromFile:
    @pytest.fixture()
    def expected_hash(self):
        return 'd41d8cd98f00b204e9800998ecf8427e'

    def test_returns_hash_from_file(self, tmp_path, expected_hash):
        test_file = tmp_path / 'Hello World.txt'
        test_file.touch()

        actual_hash = update_hash_from_file(test_file, hashlib.md5()).hexdigest()

        assert actual_hash == expected_hash

    def test_hash_is_different_if_content_is_different(self, tmp_path):
        first_file = tmp_path / 'first' / 'Hello World.txt'
        first_file.parent.mkdir()
        first_file.touch()

        second_file = tmp_path / 'second' / 'Hello World.txt'
        second_file.parent.mkdir()
        second_file.touch()

        with open(second_file, 'w') as sf:
            sf.write('test')

        first_hash = update_hash_from_file(first_file, hashlib.md5()).hexdigest()
        second_hash = update_hash_from_file(second_file, hashlib.md5()).hexdigest()

        assert first_hash != second_hash


class TestUpdateHashFromDirectory:
    @pytest.fixture
    def expected_hash(self):
        return '6d4cc784d05378770bd8394a54362152'

    def test_returns_expected_hash(self, tmp_path, expected_hash):
        test_dir = tmp_path / 'test'
        test_dir.mkdir()
        (test_dir / 'Hello World.txt').touch()
        (test_dir / 'folder').mkdir()
        (test_dir / 'folder' / 'file_1.txt').touch()
        (test_dir / 'folder' / 'file_2.txt').touch()

        actual_hash = update_hash_from_directory(test_dir, hashlib.md5()).hexdigest()

        assert actual_hash == expected_hash

    def test_renaming_a_file_changes_hash(self, tmp_path, expected_hash):
        test_dir = tmp_path / 'test'
        test_dir.mkdir()
        (test_dir / 'Hello World1.txt').touch()
        (test_dir / 'folder').mkdir()
        (test_dir / 'folder' / 'file_1.txt').touch()
        (test_dir / 'folder' / 'file_2.txt').touch()

        actual_hash = update_hash_from_directory(test_dir, hashlib.md5()).hexdigest()

        assert actual_hash != expected_hash

    def test_renaming_folder_changes_hash(self, tmp_path, expected_hash):
        test_dir = tmp_path / 'test'
        test_dir.mkdir()
        (test_dir / 'Hello World.txt').touch()
        (test_dir / 'folder1').mkdir()
        (test_dir / 'folder1' / 'file_1.txt').touch()
        (test_dir / 'folder1' / 'file_2.txt').touch()

        actual_hash = update_hash_from_directory(test_dir, hashlib.md5()).hexdigest()

        assert actual_hash != expected_hash

    def test_different_permission_does_not_change_hash(self, tmp_path, expected_hash):
        test_dir = tmp_path / 'test'
        test_dir.mkdir()
        (test_dir / 'Hello World.txt').touch(mode=0o644)  # default is 0o666
        (test_dir / 'folder').mkdir()
        (test_dir / 'folder' / 'file_1.txt').touch()
        (test_dir / 'folder' / 'file_2.txt').touch()

        actual_hash = update_hash_from_directory(test_dir, hashlib.md5()).hexdigest()

        assert actual_hash == expected_hash

    def test_changing_a_file_content_changes_hash(self, tmp_path, expected_hash):
        test_dir = tmp_path / 'test'
        test_dir.mkdir()
        file = (test_dir / 'Hello World.txt')
        file.touch()
        with open(file, 'w') as f:
            f.write('test')
        (test_dir / 'folder').mkdir()
        (test_dir / 'folder' / 'file_1.txt').touch()
        (test_dir / 'folder' / 'file_2.txt').touch()

        actual_hash = update_hash_from_directory(test_dir, hashlib.md5()).hexdigest()

        assert actual_hash != expected_hash
