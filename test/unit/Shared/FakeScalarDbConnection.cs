using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
#if NET8_0_OR_GREATER
using System.Diagnostics.CodeAnalysis;
#endif
using System.Globalization;
#if !NET8_0_OR_GREATER
using System.Threading.Tasks;
#endif

namespace AdaskoTheBeAsT.Dapper.GraphQL.TestHelpers;

#if NET8_0_OR_GREATER
internal sealed class FakeScalarDbConnection : DbConnection
#else
internal sealed class FakeScalarDbConnection : DbConnection, IAsyncDisposable
#endif
{
    private ConnectionState _state = ConnectionState.Open;

    public FakeScalarDbConnection(object scalarResult, int nonQueryResult = 1, string columnName = "Value")
    {
        ScalarResult = scalarResult;
        NonQueryResult = nonQueryResult;
        ColumnName = columnName;
    }

#if NET8_0_OR_GREATER
    [AllowNull]
#endif
    public override string ConnectionString { get; set; } = string.Empty;

    public override string Database => string.Empty;

    public override string DataSource => string.Empty;

    public override string ServerVersion => "1.0";

    public override ConnectionState State => _state;

    public string? LastCommandText { get; private set; }

    public int LastCommandTimeout { get; private set; }

    public CommandType LastCommandType { get; private set; }

    internal object ScalarResult { get; }

    internal int NonQueryResult { get; }

    internal string ColumnName { get; }

    public override void ChangeDatabase(string databaseName)
    {
    }

    public override void Close() => _state = ConnectionState.Closed;

#if !NET8_0_OR_GREATER
    public ValueTask DisposeAsync()
    {
        Dispose();
        return default;
    }

#endif
    public override void Open() => _state = ConnectionState.Open;

    internal void RecordCommand(string commandText, int commandTimeout, CommandType commandType)
    {
        LastCommandText = commandText;
        LastCommandTimeout = commandTimeout;
        LastCommandType = commandType;
    }

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
        throw new NotSupportedException();

    protected override DbCommand CreateDbCommand() =>
        new FakeScalarDbCommand(this);

    private sealed class FakeScalarDbCommand : DbCommand
    {
        private readonly FakeScalarDbConnection _connection;

        public FakeScalarDbCommand(FakeScalarDbConnection connection)
        {
            _connection = connection;
        }

#if NET8_0_OR_GREATER
        [AllowNull]
#endif
        public override string CommandText { get; set; } = string.Empty;

        public override int CommandTimeout { get; set; }

        public override CommandType CommandType { get; set; } = CommandType.Text;

        public override bool DesignTimeVisible { get; set; }

        public override UpdateRowSource UpdatedRowSource { get; set; }

        protected override DbConnection? DbConnection { get; set; }

        protected override DbParameterCollection DbParameterCollection { get; } = new FakeDbParameterCollection();

        protected override DbTransaction? DbTransaction { get; set; }

        public override void Cancel()
        {
        }

        public override int ExecuteNonQuery()
        {
            _connection.RecordCommand(CommandText, CommandTimeout, CommandType);
            return _connection.NonQueryResult;
        }

        public override object? ExecuteScalar()
        {
            _connection.RecordCommand(CommandText, CommandTimeout, CommandType);
            return _connection.ScalarResult;
        }

        public override void Prepare()
        {
        }

        protected override DbParameter CreateDbParameter() => new FakeDbParameter();

        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
        {
            _connection.RecordCommand(CommandText, CommandTimeout, CommandType);
            return new SingleValueDbDataReader(_connection.ScalarResult, _connection.ColumnName);
        }
    }

    private sealed class FakeDbParameter : DbParameter
    {
        public override DbType DbType { get; set; }

        public override ParameterDirection Direction { get; set; }

        public override bool IsNullable { get; set; }

#if NET8_0_OR_GREATER
        [AllowNull]
#endif
        public override string ParameterName { get; set; } = string.Empty;

        public override int Size { get; set; }

#if NET8_0_OR_GREATER
        [AllowNull]
#endif
        public override string SourceColumn { get; set; } = string.Empty;

        public override bool SourceColumnNullMapping { get; set; }

        public override object? Value { get; set; }

        public override void ResetDbType()
        {
        }
    }

    private sealed class FakeDbParameterCollection : DbParameterCollection
    {
        private readonly List<object> _list = [];

        public override int Count => _list.Count;

        public override object SyncRoot { get; } = new object();

        public override int Add(object value)
        {
            _list.Add(value);
            return _list.Count - 1;
        }

        public override void AddRange(Array values)
        {
        }

        public override void Clear() => _list.Clear();

        public override bool Contains(object value) => _list.Contains(value);

        public override bool Contains(string value) => false;

        public override void CopyTo(Array array, int index)
        {
        }

        public override IEnumerator GetEnumerator() => _list.GetEnumerator();

        public override int IndexOf(object value) => _list.IndexOf(value);

        public override int IndexOf(string parameterName) => -1;

        public override void Insert(int index, object value) => _list.Insert(index, value);

        public override void Remove(object value) => _list.Remove(value);

        public override void RemoveAt(int index) => _list.RemoveAt(index);

        public override void RemoveAt(string parameterName)
        {
        }

        protected override DbParameter GetParameter(int index) => (DbParameter)_list[index];

        protected override DbParameter GetParameter(string parameterName) => throw new NotSupportedException();

        protected override void SetParameter(int index, DbParameter value) => _list[index] = value;

        protected override void SetParameter(string parameterName, DbParameter value)
        {
        }
    }

    private sealed class SingleValueDbDataReader : DbDataReader
    {
        private readonly object _value;
        private readonly string _columnName;
        private bool _hasRead;
        private bool _isClosed;

        public SingleValueDbDataReader(object value, string columnName)
        {
            _value = value;
            _columnName = columnName;
        }

        public override int Depth => 0;

        public override int FieldCount => 1;

        public override bool HasRows => true;

        public override bool IsClosed => _isClosed;

        public override int RecordsAffected => 0;

        public override object this[int ordinal] => _value;

        public override object this[string name] => _value;

        public override void Close() => _isClosed = true;

        public override bool GetBoolean(int ordinal) => Convert.ToBoolean(_value, CultureInfo.InvariantCulture);

        public override byte GetByte(int ordinal) => Convert.ToByte(_value, CultureInfo.InvariantCulture);

        public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) => 0;

        public override char GetChar(int ordinal) => Convert.ToChar(_value, CultureInfo.InvariantCulture);

        public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length) => 0;

        public override string GetDataTypeName(int ordinal) => _value.GetType().Name;

        public override DateTime GetDateTime(int ordinal) => Convert.ToDateTime(_value, CultureInfo.InvariantCulture);

        public override decimal GetDecimal(int ordinal) => Convert.ToDecimal(_value, CultureInfo.InvariantCulture);

        public override double GetDouble(int ordinal) => Convert.ToDouble(_value, CultureInfo.InvariantCulture);

        public override IEnumerator GetEnumerator() => throw new NotSupportedException();

        public override Type GetFieldType(int ordinal) => _value.GetType();

        public override float GetFloat(int ordinal) => Convert.ToSingle(_value, CultureInfo.InvariantCulture);

        public override Guid GetGuid(int ordinal) => (Guid)_value;

        public override short GetInt16(int ordinal) => Convert.ToInt16(_value, CultureInfo.InvariantCulture);

        public override int GetInt32(int ordinal) => Convert.ToInt32(_value, CultureInfo.InvariantCulture);

        public override long GetInt64(int ordinal) => Convert.ToInt64(_value, CultureInfo.InvariantCulture);

        public override string GetName(int ordinal) => _columnName;

        public override int GetOrdinal(string name) => 0;

        public override string GetString(int ordinal) => Convert.ToString(_value, CultureInfo.InvariantCulture) ?? string.Empty;

        public override object GetValue(int ordinal) => _value;

        public override int GetValues(object[] values)
        {
            values[0] = _value;
            return 1;
        }

        public override bool IsDBNull(int ordinal) => false;

        public override bool NextResult() => false;

        public override bool Read()
        {
            if (_hasRead)
            {
                return false;
            }

            _hasRead = true;
            return true;
        }
    }
}
