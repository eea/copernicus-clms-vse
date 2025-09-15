import os
import shutil
import sys

from logzero import logger
import pytest

from clms_vse.repo.activity_type import ActivityType
from clms_vse.repo.clmsvse_repo import ClmsVseRepo
from clms_vse.repo.status import Status
from clms_vse.validation.clms_vse_exception import ClmsVseException
from tasks import (
    run_validation,
    import_module_and_process_task,
    handle_job_finalisation,
    handle_step_failure
)
import tasks


class TestRunValidation:
    @pytest.fixture
    def src_folder(self):
        top_dir = os.path.dirname(os.path.dirname(__file__))
        return os.path.join(top_dir, 'src')

    @staticmethod
    def mock_check_database_connection(*args):
        return True

    @staticmethod
    def mock_get_job_status(*args):
        return Status.Started

    @staticmethod
    def mock_generic_function(*args, **kwargs):
        return

    def test_raises_runtime_error_if_version_folder_does_not_exist(self, tmp_path, monkeypatch):
        monkeypatch.setattr(tasks, 'CLMS_VSE_WORKER_VERSIONS_DIR', tmp_path)
        monkeypatch.setattr(tasks, 'handle_step_failure', self.mock_generic_function)
        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_status', self.mock_get_job_status)
        monkeypatch.setattr(ClmsVseRepo, 'update_step_status', self.mock_generic_function)
        monkeypatch.setattr(ClmsVseRepo, 'insert_step_activity', self.mock_generic_function)

        # Set propagate to True for caplog to record the logs
        logger.propagate = True

        with pytest.raises(ClmsVseException) as e:
            run_validation(1, 'validation.boundary_check', job_id=1, step_id=2)

        assert f'Version folder does not exist: {tmp_path / 'v1'}' in str(e.value)

    def test_imports_correct_version(self, monkeypatch, tmp_path, mocker):
        # Arrange
        monkeypatch.setattr(tasks, 'CLMS_VSE_WORKER_VERSIONS_DIR', tmp_path)
        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_status', self.mock_get_job_status)
        monkeypatch.setattr(ClmsVseRepo, 'update_step_status', self.mock_generic_function)

        # Use mocker to then assert the arguments called
        mock_insert_step_activity = mocker.patch.object(ClmsVseRepo, 'insert_step_activity')

        v1_path = tmp_path / 'v1' / 'clms_vse'
        v1_path.mkdir(parents=True)
        (v1_path / '__init__.py').touch()
        with open(v1_path / 'a.py', 'w') as f:
            f.write("""
def main(job_id, step_id):
    return True, 3
                    """)

        v2_path = tmp_path / 'v2' / 'clms_vse'
        v2_path.mkdir(parents=True)
        (v2_path / '__init__.py').touch()
        with open(v2_path / 'a.py', 'w') as f:
            f.write("""
def main(job_id, step_id):
    return True, 42
                    """)

        # Act
        run_validation(1, 'a', job_id=1, step_id=2)
        # Assert
        mock_insert_step_activity.assert_called_with(2, ActivityType.JobStepComplete, 3)

        # Act
        run_validation(2, 'a', job_id=1, step_id=2)
        # Assert
        mock_insert_step_activity.assert_called_with(2, ActivityType.JobStepComplete, 42)

    def test_raises_clms_vse_exception_when_importing_a_module_from_local_version(self, monkeypatch, tmp_path):
        # Arrange
        monkeypatch.setattr(tasks, 'CLMS_VSE_WORKER_VERSIONS_DIR', tmp_path)
        monkeypatch.setattr(tasks, 'handle_step_failure', self.mock_generic_function)
        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_status', self.mock_get_job_status)
        monkeypatch.setattr(ClmsVseRepo, 'update_step_status', self.mock_generic_function)
        monkeypatch.setattr(ClmsVseRepo, 'insert_step_activity', self.mock_generic_function)

        v1_path = tmp_path / 'v1' / 'clms_vse'
        v1_path.mkdir(parents=True)
        (v1_path / '__init__.py').touch()
        with open(v1_path / 'a.py', 'w') as f:
            f.write("""
import clms_vse.repo.db_repo


def main(job_id, step_id):
    return 3
                    """)

        # Act
        with pytest.raises(ClmsVseException) as e:
            run_validation(1, 'a', job_id=1, step_id=2)

        # Assert
        assert "No module named 'clms_vse.repo'" in str(e.value)

    def test_removes_version_folder_from_sys_path_even_if_module_not_found_is_raised(self, monkeypatch, tmp_path):
        # Arrange
        monkeypatch.setattr(tasks, 'CLMS_VSE_WORKER_VERSIONS_DIR', tmp_path)
        monkeypatch.setattr(tasks, 'handle_step_failure', self.mock_generic_function)
        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)
        monkeypatch.setattr(ClmsVseRepo, 'get_job_status', self.mock_get_job_status)
        monkeypatch.setattr(ClmsVseRepo, 'update_step_status', self.mock_generic_function)
        monkeypatch.setattr(ClmsVseRepo, 'insert_step_activity', self.mock_generic_function)

        v1_path = tmp_path / 'v1' / 'clms_vse'
        v1_path.mkdir(parents=True)
        (v1_path / '__init__.py').touch()
        with open(v1_path / 'a.py', 'w') as f:
            f.write("""
def main(job_id, step_id):
    return 3
                    """)

        # Act
        with pytest.raises(ClmsVseException):
            run_validation(1, 'b', job_id=1, step_id=2)

        # Assert
        assert str(tmp_path / 'v1') not in sys.path

    def test_retries_if_validation_raises_connection_error(self, caplog, tmp_path, monkeypatch, src_folder):
        monkeypatch.setattr(tasks, 'CLMS_VSE_WORKER_VERSIONS_DIR', tmp_path)

        (tmp_path / 'v1').mkdir()

        shutil.copytree(os.path.join(src_folder, 'clms_vse'), (tmp_path / 'v1' / 'clms_vse'))

        # Set propagate to True for caplog to record the logs
        logger.propagate = True

        with pytest.raises(ConnectionError) as e:
            run_validation(1, 'validation.boundary_check', job_id=1, step_id=2)

        assert 'Unable to connect to database: ' in str(e.value)
        assert 'Retry running task because of database connection error' in caplog.text

    def test_calls_handle_step_failure_with_error_message_if_task_raises_clms_vse_exception(self, mocker, monkeypatch,
                                                                                            tmp_path, src_folder):
        # Arrange
        monkeypatch.setattr(tasks, 'CLMS_VSE_WORKER_VERSIONS_DIR', tmp_path)
        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)

        def mock_import_module_and_process_task(*args):
            raise ClmsVseException('Task failed')

        monkeypatch.setattr(tasks, 'import_module_and_process_task', mock_import_module_and_process_task)

        mock_handle_step_failure = mocker.patch.object(tasks, 'handle_step_failure')

        # Act
        with pytest.raises(ClmsVseException):
            run_validation(1, 'a', job_id=1, step_id=2)

        # Assert
        mock_handle_step_failure.assert_called_once_with(mocker.ANY, 1, 2, 'Task failed')

    def test_calls_handle_step_failure_with_generic_message_if_task_raises_clms_vse_exception(self, mocker, monkeypatch,
                                                                                              tmp_path, src_folder):
        # Arrange
        monkeypatch.setattr(tasks, 'CLMS_VSE_WORKER_VERSIONS_DIR', tmp_path)
        monkeypatch.setattr(ClmsVseRepo, 'check_database_connection', self.mock_check_database_connection)

        def mock_import_module_and_process_task(*args):
            raise Exception('Task failed')

        monkeypatch.setattr(tasks, 'import_module_and_process_task', mock_import_module_and_process_task)

        mock_handle_step_failure = mocker.patch.object(tasks, 'handle_step_failure')

        # Act
        with pytest.raises(Exception):
            run_validation(1, 'a', job_id=1, step_id=2)

        # Assert
        mock_handle_step_failure.assert_called_once_with(mocker.ANY, 1, 2,
                                                         'An unexpected error occurred when processing the task, please contact the support team')


class TestImportModuleAndProcessTask:
    @pytest.fixture
    def mock_successful_task(self, monkeypatch, tmp_path):
        monkeypatch.setattr(tasks, 'CLMS_VSE_WORKER_VERSIONS_DIR', tmp_path)
        v10_path = tmp_path / 'v10' / 'clms_vse'
        v10_path.mkdir(parents=True)
        (v10_path / '__init__.py').touch()
        with open(v10_path / 'mock_task.py', 'w') as f:
            f.write("""
def main(job_id, step_id):
    return True, None
                    """)

    def test_calls_job_finalisation_if_for_final_task(self, mocker):
        mock_clms_vse_repo = mocker.Mock()
        mock_clms_vse_repo.get_job_status.return_value = Status.Started

        mock_handle_job_finalisation = mocker.patch.object(tasks, 'handle_job_finalisation')

        import_module_and_process_task(mock_clms_vse_repo, 4, 2, 'job_finalisation', 10, {})

        mock_handle_job_finalisation.assert_called_once_with(mock_clms_vse_repo, 4, Status.Started)

    def test_skips_step_and_creates_step_skipped_activity_if_job_failed(self, mocker):
        mock_clms_vse_repo = mocker.Mock()
        mock_clms_vse_repo.get_job_status.return_value = Status.Failed

        import_module_and_process_task(mock_clms_vse_repo, 4, 2, 'mock_task', 10, {})

        mock_clms_vse_repo.update_step_status.assert_called_once_with(2, Status.Skipped, started_at=mocker.ANY,
                                                                      ended_at=mocker.ANY)
        mock_clms_vse_repo.insert_step_activity.assert_called_once_with(2, ActivityType.JobStepSkipped,
                                                                        'Skipping step due to previous failure')

    def test_skips_step_and_creates_step_skipped_activity_if_job_aborted(self, mocker):
        mock_clms_vse_repo = mocker.Mock()
        mock_clms_vse_repo.get_job_status.return_value = Status.Aborted

        import_module_and_process_task(mock_clms_vse_repo, 4, 2, 'mock_task', 10, {})

        mock_clms_vse_repo.update_step_status.assert_called_once_with(2, Status.Skipped, started_at=mocker.ANY,
                                                                      ended_at=mocker.ANY)
        mock_clms_vse_repo.insert_step_activity.assert_called_once_with(2, ActivityType.JobStepSkipped,
                                                                        'Skipping step due to job being aborted')

    def test_sets_job_status_to_started_and_creates_step_started_activity_if_pending(self, mocker,
                                                                                     mock_successful_task):
        mock_clms_vse_repo = mocker.Mock()
        mock_clms_vse_repo.get_job_status.return_value = Status.Pending

        import_module_and_process_task(mock_clms_vse_repo, 4, 2, 'mock_task', 10, {})

        mock_clms_vse_repo.update_job_status.assert_called_once_with(4, Status.Started)
        mock_clms_vse_repo.insert_job_activity.assert_called_once_with(4, ActivityType.JobStarted)

    def test_sets_step_status_to_started_and_creates_step_started_activity(self, mocker, mock_successful_task):
        mock_clms_vse_repo = mocker.Mock()
        mock_clms_vse_repo.get_job_status.return_value = Status.Pending

        import_module_and_process_task(mock_clms_vse_repo, 4, 2, 'mock_task', 10, {})

        mock_clms_vse_repo.update_step_status.assert_any_call(2, Status.Started, started_at=mocker.ANY)
        mock_clms_vse_repo.insert_step_activity.assert_any_call(2, ActivityType.JobStepStarted)

    def test_sets_step_status_to_complete_if_task_returns_true_and_creates_step_complete_activity(self, mocker,
                                                                                                  mock_successful_task):
        mock_clms_vse_repo = mocker.Mock()
        mock_clms_vse_repo.get_job_status.return_value = Status.Pending

        import_module_and_process_task(mock_clms_vse_repo, 4, 2, 'mock_task', 10, {})

        mock_clms_vse_repo.update_step_status.assert_called_with(2, Status.Complete, ended_at=mocker.ANY)
        mock_clms_vse_repo.insert_step_activity.assert_called_with(2, ActivityType.JobStepComplete, None)

    def test_sets_step_status_to_skipped_if_task_returns_false_and_creates_step_skipped_activity(self, mocker,
                                                                                                 monkeypatch, tmp_path):
        mock_clms_vse_repo = mocker.Mock()
        mock_clms_vse_repo.get_job_status.return_value = Status.Pending

        monkeypatch.setattr(tasks, 'CLMS_VSE_WORKER_VERSIONS_DIR', tmp_path)
        v10_path = tmp_path / 'v10' / 'clms_vse'
        v10_path.mkdir(parents=True)
        (v10_path / '__init__.py').touch()
        with open(v10_path / 'mock_task.py', 'w') as f:
            f.write("""
def main(job_id, step_id):
    return False, 'Mock task skipped'
                    """)

        import_module_and_process_task(mock_clms_vse_repo, 4, 2, 'mock_task', 10, {})

        mock_clms_vse_repo.update_step_status.assert_called_with(2, Status.Skipped, ended_at=mocker.ANY)
        mock_clms_vse_repo.insert_step_activity.assert_called_with(2, ActivityType.JobStepSkipped, 'Mock task skipped')


class TestHandleJobFinalisation:
    def test_sets_job_as_failed_and_creates_job_failed_activity_if_job_has_failed_step_and_not_failed_yet(self, mocker):
        mock_clms_vse_repo = mocker.Mock()
        mock_clms_vse_repo.check_for_any_failed_step.return_value = True

        handle_job_finalisation(mock_clms_vse_repo, 4, Status.Started)

        mock_clms_vse_repo.update_job_status.assert_called_once_with(4, Status.Failed)
        mock_clms_vse_repo.insert_job_activity.assert_called_once_with(4, ActivityType.JobFailed)

    def test_does_not_update_status_if_job_has_failed_step_and_already_failed(self, mocker):
        mock_clms_vse_repo = mocker.Mock()
        mock_clms_vse_repo.check_for_any_failed_step.return_value = True

        handle_job_finalisation(mock_clms_vse_repo, 4, Status.Failed)

        mock_clms_vse_repo.update_job_status.assert_not_called()
        mock_clms_vse_repo.insert_job_activity.assert_not_called()

    def test_sets_job_as_complete_and_creates_job_complete_activity_if_no_step_failed(self, mocker):
        mock_clms_vse_repo = mocker.Mock()
        mock_clms_vse_repo.check_for_any_failed_step.return_value = False

        handle_job_finalisation(mock_clms_vse_repo, 4, Status.Failed)

        mock_clms_vse_repo.update_job_status.assert_called_once_with(4, Status.Complete)
        mock_clms_vse_repo.insert_job_activity.assert_called_once_with(4, ActivityType.JobComplete)

    def test_takes_no_action_if_job_has_been_aborted(self, mocker):
        mock_clms_vse_repo = mocker.Mock()
        mock_clms_vse_repo.check_for_any_failed_step.return_value = False

        handle_job_finalisation(mock_clms_vse_repo, 4, Status.Aborted)

        mock_clms_vse_repo.update_job_status.assert_not_called()
        mock_clms_vse_repo.insert_job_activity.assert_not_called()


class TestHandleStepFailure:
    def test_sets_step_to_failed_creates_step_failed_activity(self, mocker):
        mock_clms_vse_repo = mocker.Mock()

        handle_step_failure(mock_clms_vse_repo, 4, 2, 'Task failed')

        mock_clms_vse_repo.update_step_status.assert_called_once_with(2, Status.Failed, ended_at=mocker.ANY)
        mock_clms_vse_repo.insert_step_activity.assert_called_once_with(2, ActivityType.JobStepFailed, 'Task failed')

    def test_sets_job_to_failed_creates_job_failed_activity_if_step_set_to_fail_job_on_error(self, mocker):
        mock_clms_vse_repo = mocker.Mock()
        mock_clms_vse_repo.get_step_fail_job_on_error.return_value = True

        handle_step_failure(mock_clms_vse_repo, 4, 2, 'Task failed')

        mock_clms_vse_repo.update_job_status.assert_called_once_with(4, Status.Failed)
        mock_clms_vse_repo.insert_job_activity.assert_called_once_with(4, ActivityType.JobFailed)

    def test_does_not_update_job_status_if_step_not_set_to_fail_job_on_error(self, mocker):
        mock_clms_vse_repo = mocker.Mock()
        mock_clms_vse_repo.get_step_fail_job_on_error.return_value = False

        handle_step_failure(mock_clms_vse_repo, 4, 2, 'Task failed')

        mock_clms_vse_repo.update_job_status.assert_not_called()
        mock_clms_vse_repo.insert_job_activity.assert_not_called()
