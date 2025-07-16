import pytest

from clms_vse.repo.db_repo import DbRepo


class TestCheckDatabaseConnection:
    def test_raises_connection_error_if_connection_fails(self):
        db_repo = DbRepo('test', 'test', 'test', 'test', 'test')

        with pytest.raises(ConnectionError) as e:
            db_repo.check_database_connection()

        assert 'Unable to connect to database: test:5432/test' in str(e.value)

    def test_no_error_if_connection_succeeds(self, monkeypatch):
        def mock_execute_select(*args):
            return

        monkeypatch.setattr(DbRepo, 'execute_select', mock_execute_select)

        db_repo = DbRepo('test', 'test', 'test', 'test', 'test')
        assert db_repo.check_database_connection() is None
