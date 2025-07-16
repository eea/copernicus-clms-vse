import numpy as np
import pandas as pd
import psycopg2
from psycopg2.extensions import register_adapter, AsIs, Float
import psycopg2.extras

# Register adapters for numpy types
register_adapter(np.int32, AsIs)
register_adapter(np.int64, AsIs)
register_adapter(np.float32, AsIs)
register_adapter(np.float64, AsIs)

# Register adapter for np.nan
# See: https://stackoverflow.com/a/32257903/3628232
register_adapter(float, lambda f: AsIs('NULL') if np.isnan(f) else Float(f))

# Register adapter for pandas NA (i.e. null integer data)
# NOTE: Must use protected member, rather than pd.NA, as pd.NA is just defined as None
register_adapter(pd._libs.missing.NAType, lambda i: AsIs('NULL'))

# Register adapter for json
#   https://www.psycopg.org/docs/extras.html#json-adaptation
register_adapter(dict, psycopg2.extras.Json)


class DbRepo(object):
    def __init__(self, host, database, user, password, schema, port=5432, connection_timeout=20):
        """
        Initialise a PostgreSQL database repository.

        :param host: Hostname or IP address of the PostgreSQL server.
        :type host: str

        :param database: Name of the database.
        :type database: str

        :param user: Login role username.
        :type user: str

        :param password: Password for the given login role.
        :type password: str

        :param schema: Default schema to use for queries.
        :type schema: str

        :param port: Connection port number
        :type port: int

        :param connection_timeout: Time in seconds to wait for a connection.
        :type connection_timeout: int
        """
        self.host = host
        self.database = database
        self.user = user
        self.password = password
        self.schema = schema
        self.port = port
        self.connection_timeout = connection_timeout

    def check_database_connection(self):
        """
        Test database connection
        """
        try:
            query = """SELECT 1"""
            self.execute_select(query)
        except Exception as e:
            error_msg = f"Unable to connect to database: {self.host}:{self.port}/{self.database}"
            raise ConnectionError(error_msg) from e

    def execute_select(self, query, values=None):
        """
        Execute the given query and return the results as a list of named tuples.

        :param query: SQL query with optional parameter placeholders.
        :type query: str

        :param values: Optional query parameter values.
        :type values: list or tuple or dict

        :return: DataFrame containing query results.
        :rtype: pandas.DataFrame
        """
        # Set search path
        query = f"SET search_path = {self.schema}, public; {query}"

        # Execute query and return results as a list of named tuples
        with self._get_db_conn() as conn:
            with conn.cursor(cursor_factory=psycopg2.extras.NamedTupleCursor) as cur:
                cur.execute(query, values)
                results = cur.fetchall()

        results_df = pd.DataFrame(results)
        return results_df

    def execute_command(self, query, values=None):
        """
        Execute the given query command and return the number of rows affected.

        :param query: SQL query with optional parameter placeholders.
        :type query: str

        :param values: Optional query parameter values.
        :type values: list or tuple

        :return: Number of rows affected.
        :rtype: int
        """
        # Set search path
        query = f"SET search_path = {self.schema}, public; {query}"

        # Execute command
        with self._get_db_conn() as conn:
            with conn.cursor() as cur:
                cur.execute(query, values)
                rowcount = cur.rowcount
                conn.commit()
        return rowcount

    def execute_values(self, query, values, fetch=False):
        """
        Execute a statement using VALUES with a sequence of parameters.

        :param query: The query to execute. It must contain a single %s placeholder, which will be replaced
        by a VALUES list.
        :type query: str

        :param values: List of sequences or dictionaries with the arguments to send to the query.
        :type values: list[tuple] or list[dict]

        :param fetch: If True return the query results as a list. Useful for queries with a RETURNING clause.
        :type fetch: bool

        :return: None if fetch is False, or list of named tuples, using column name as name.
        :rtype: None or list
        """
        # Set search path
        query = f"SET search_path = {self.schema}, public; {query}"

        # Execute query
        # NOTE: Due to how PostgreSQL interprets data types, when ALL of a column's values are NULL in a FROM (VALUES ())
        #       statement, the NULL values will be treated as text and the query will fail with a data type error; see:
        #       https://dba.stackexchange.com/q/228046/123763
        #       https://github.com/psycopg/psycopg2/issues/583
        #       The only way to fix it is to explicitly cast the NULL values to the correct type.
        with self._get_db_conn() as conn:
            with conn.cursor(cursor_factory=psycopg2.extras.NamedTupleCursor) as cur:
                results = psycopg2.extras.execute_values(cur, query, values, fetch=fetch)
                conn.commit()
        return results

    def _get_db_conn(self):
        """ Get a connection to the database. """
        conn = psycopg2.connect(host=self.host, dbname=self.database, user=self.user, password=self.password,
                                connect_timeout=self.connection_timeout, port=self.port)
        return conn
