using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using Dapper;

namespace AdaskoTheBeAsT.Dapper.GraphQL.Oracle.Extensions;

public static class OracleIdentity
{
    public static TIdentityType NextIdentity<TEntityType, TIdentityType>(IDbConnection dbConnection, Expression<Func<TEntityType, TIdentityType>> identityNameSelector)
        where TEntityType : class
    {
        var memberExpression = GetMemberExpression(identityNameSelector);
        var sql = BuildNextIdentitySql<TEntityType>(memberExpression.Member.Name);
        return dbConnection.Query<TIdentityType>(sql).Single();
    }

    public static async Task<TIdentityType> NextIdentityAsync<TEntityType, TIdentityType>(IDbConnection dbConnection, Expression<Func<TEntityType, TIdentityType>> identityNameSelector)
        where TEntityType : class
    {
        var memberExpression = GetMemberExpression(identityNameSelector);
        var sql = BuildNextIdentitySql<TEntityType>(memberExpression.Member.Name);
        var result = await dbConnection.QueryAsync<TIdentityType>(sql).ConfigureAwait(false);
        return result.Single();
    }

    private static MemberExpression GetMemberExpression<TEntityType, TIdentityType>(Expression<Func<TEntityType, TIdentityType>> identityNameSelector)
    {
        if (identityNameSelector.Body is not MemberExpression memberExpression)
        {
            throw new NotSupportedException("Cannot execute an Oracle identity with an expression of type " + identityNameSelector.Body.NodeType);
        }

        return memberExpression;
    }

    private static string BuildNextIdentitySql<TEntityType>(string memberName)
    {
        var sequenceName = string.Concat(
            typeof(TEntityType).Name.ToUpper(CultureInfo.InvariantCulture),
            "_",
            memberName.ToUpper(CultureInfo.InvariantCulture),
            "_SEQ");

        var sb = new StringBuilder();
        sb.Append("SELECT ").Append(sequenceName).Append(".NEXTVAL FROM DUAL");
        return sb.ToString();
    }
}
