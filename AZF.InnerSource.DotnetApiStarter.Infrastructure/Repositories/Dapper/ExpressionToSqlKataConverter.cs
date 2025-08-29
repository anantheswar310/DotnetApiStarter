using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading.Tasks;
using Dapper;
using Npgsql;
using SqlKata;
using SqlKata.Compilers;

namespace AZF.InnerSource.DotnetApiStarter.Infrastructure.Repositories.Dapper
{
    public class ExpressionToSqlKataConverter
    {
        /// <summary>
        /// Applies a LINQ predicate expression as a WHERE clause to a SqlKata Query.
        /// Handles complex expressions including AND/OR logic, comparisons, and string methods.
        /// </summary>
        /// <typeparam name="T">The type of the entity.</typeparam>
        /// <param name="query">The SqlKata Query instance to apply the WHERE clause to.</param>
        /// <param name="predicate">The LINQ predicate expression (e.g., tc => tc.Email == "test" && tc.Id > 1).</param>
        /// <returns>The modified SqlKata Query instance.</returns>
        public static Query ApplyWhere<T>(Query query, Expression<Func<T, bool>> predicate, bool ignoreCase = false)
        {
            // Convert the predicate body into an action that applies the WHERE conditions to a Query.
            var whereAction = ConvertExpression(predicate.Body);
            // Execute the action on the provided query.
            whereAction(query);
            return query;
        }

        /// <summary>
        /// Applies a LINQ order by expression as an ORDER BY clause to a SqlKata Query.
        /// </summary>
        /// <typeparam name="T">The type of the entity.</typeparam>
        /// <param name="query">The SqlKata Query instance to apply the ORDER BY clause to.</param>
        /// <param name="orderBy">The LINQ expression specifying the property to order by (e.g., tc => tc.Name).</param>
        /// <param name="ascending">True for ascending order, false for descending.</param>
        /// <returns>The modified SqlKata Query instance.</returns>
        public static Query ApplyOrderBy<T>(Query query, Expression<Func<T, object>> orderBy, bool ascending = true, bool ignoreCase = false)
        {
            // Extract the column name from the orderBy expression.
            var column = GetColumnName(orderBy.Body);
            // Apply the ORDER BY clause to the query.
            return ascending ? query.OrderBy(column) : query.OrderByDesc(column);
        }

        /// <summary>
        /// Converts a LINQ Expression into an Action that applies the corresponding SqlKata WHERE clause(s).
        /// This method handles binary expressions (AND, OR, comparisons) and method call expressions (string methods).
        /// </summary>
        /// <param name="expression">The LINQ Expression to convert.</param>
        /// <returns>An Action<Query> that, when invoked, applies the WHERE conditions to the given Query.</returns>
        /// <exception cref="NotSupportedException">Thrown if the expression type is not supported.</exception>
        private static Action<Query> ConvertExpression(Expression expression)
        {
            switch (expression)
            {
                case BinaryExpression binary:
                    return ConvertBinaryExpression(binary);
                case MethodCallExpression method:
                    return ConvertMethodCallExpression(method);
                case ConstantExpression constant when constant.Value is bool b && b == true:
                    // Handles cases where the predicate is simply 'true' (e.g., tc => true), resulting in no where clause.
                    return q => { /* do nothing */ };
                default:
                    throw new NotSupportedException($"Expression type {expression.NodeType} is not supported");
            }
        }

        /// <summary>
        /// Converts a BinaryExpression (e.g., 'a == b', 'a && b', 'a || b') into an Action that applies SqlKata WHERE clauses.
        /// This method handles both comparison operators and logical operators (AND, OR) recursively.
        /// </summary>
        /// <param name="binary">The BinaryExpression to convert.</param>
        /// <returns>An Action<Query> that applies the binary expression's conditions to a Query.</returns>
        /// <exception cref="NotSupportedException">Thrown if the binary expression's node type is not supported.</exception>
        private static Action<Query> ConvertBinaryExpression(BinaryExpression binary)
        {
            // Handle logical AND (&&)
            if (binary.NodeType == ExpressionType.AndAlso)
            {
                var leftAction = ConvertExpression(binary.Left);
                var rightAction = ConvertExpression(binary.Right);
                // Apply both left and right conditions within a nested WHERE group (AND by default).
                return q => q.Where(subQuery => { leftAction(subQuery); rightAction(subQuery); return subQuery; });
            }
            // Handle logical OR (||)
            else if (binary.NodeType == ExpressionType.OrElse)
            {
                var leftAction = ConvertExpression(binary.Left);
                var rightAction = ConvertExpression(binary.Right);
                // Apply both left and right conditions within an OR WHERE group.
                //return q => q.OrWhere(subQuery => { leftAction(subQuery); rightAction(subQuery); return subQuery; });
                //return q => { leftAction(q); rightAction(q); };
                return q =>
                {
                    q.Where(subQ => { leftAction(subQ); return subQ; });
                    q.OrWhere(subQ => { rightAction(subQ); return subQ; });
                };
            }
            // Handle comparison operators (e.g., ==, !=, >, <)
            else
            {
                var column = GetColumnName(binary.Left);
                var value = GetValue(binary.Right);
                var op = GetOperator(binary.NodeType);
                // Apply a simple WHERE clause.
                return q => q.Where(column, op, value);
            }
        }

        /// <summary>
        /// Converts a MethodCallExpression (e.g., string.Contains, string.StartsWith, string.EndsWith)
        /// into an Action that applies the corresponding SqlKata WHERE clause.
        /// </summary>
        /// <param name="method">The MethodCallExpression to convert.</param>
        /// <returns>An Action<Query> that applies the method call's condition to a Query.</returns>
        /// <exception cref="NotSupportedException">Thrown if the method is not supported.</exception>
        private static Action<Query> ConvertMethodCallExpression(MethodCallExpression method)
        {
            if (method.Method.Name == nameof(string.Contains) && method.Object != null)
            {
                var column = GetColumnName(method.Object); // The string instance (e.g., tc.Email) is the column.
                var value = GetValue(method.Arguments[0]); // The argument is the value to search for.
                return q => q.WhereRaw($"LOWER({column}) LIKE LOWER(?)", $"{value}%");
                //return q => q.Where(column, "like", $"%{value}");
            }

            if (method.Method.Name == nameof(string.StartsWith) && method.Object != null)
            {
                var column = GetColumnName(method.Object);
                var value = GetValue(method.Arguments[0]);
                return q => q.WhereRaw($"LOWER({column}) LIKE LOWER(?)", $"{value}%");
                //return q => q.Where(column, "like", $"{value}%");
            }

            if (method.Method.Name == nameof(string.EndsWith) && method.Object != null)
            {
                var column = GetColumnName(method.Object);
                var value = GetValue(method.Arguments[0]);
                return q => q.WhereRaw($"LOWER({column}) LIKE LOWER(?)", $"{value}%");
                //return q => q.Where(column, "like", $"%{value}");
            }

            throw new NotSupportedException($"Method {method.Method.Name} is not supported");
        }

        /// <summary>
        /// Extracts the column name (converted to snake_case) from a MemberExpression.
        /// </summary>
        /// <param name="expression">The expression representing the member (property).</param>
        /// <returns>The snake_case column name.</returns>
        /// <exception cref="NotSupportedException">Thrown if the expression type cannot be converted to a column name.</exception>
        private static string GetColumnName(Expression expression)
        {
            switch (expression)
            {
                case MemberExpression member:
                    return ToSnakeCase(member.Member.Name);
                case UnaryExpression unary when unary.NodeType == ExpressionType.Convert:
                    return GetColumnName(unary.Operand);
                case MethodCallExpression method when method.Object != null:
                    // Recursively extract the member from the method's object (e.g., x.Email in x.Email.Contains(...))
                    return GetColumnName(method.Object);
                default:
                    throw new NotSupportedException($"Cannot extract column name from {expression.GetType()}");
            }
        }

        /// <summary>
        /// Extracts the value from an expression. Handles constant values and member access values.
        /// </summary>
        /// <param name="expression">The expression representing the value.</param>
        /// <returns>The extracted value.</returns>
        /// <exception cref="NotSupportedException">Thrown if the expression type cannot be converted to a value.</exception>
        private static object GetValue(Expression expression)
        {
            switch (expression)
            {
                case ConstantExpression constant:
                    return constant.Value ?? DBNull.Value;
                case MemberExpression member:
                    // Compile the member access to get its value at runtime.
                    var objectMember = Expression.Convert(member, typeof(object));
                    var getterLambda = Expression.Lambda<Func<object>>(objectMember);
                    return getterLambda.Compile()();
                case UnaryExpression unary when unary.NodeType == ExpressionType.Convert:
                    // Recursively get the value from the operand of a convert expression.
                    return GetValue(unary.Operand);
                default:
                    // For other complex expressions, try to compile and evaluate them.
                    var exprObjectMember = Expression.Convert(expression, typeof(object));
                    var exprGetterLambda = Expression.Lambda<Func<object>>(exprObjectMember);
                    return exprGetterLambda.Compile()();
            }
        }

        /// <summary>
        /// Converts a LINQ ExpressionType (comparison operator) to its corresponding SqlKata operator string.
        /// </summary>
        /// <param name="nodeType">The ExpressionType of the binary operator.</param>
        /// <returns>The string representation of the operator for SqlKata.</returns>
        /// <exception cref="NotSupportedException">Thrown if the operator is not supported.</exception>
        private static string GetOperator(ExpressionType nodeType)
        {
            return nodeType switch
            {
                ExpressionType.Equal => "=",
                ExpressionType.NotEqual => "!=",
                ExpressionType.GreaterThan => ">",
                ExpressionType.GreaterThanOrEqual => ">=",
                ExpressionType.LessThan => "<",
                ExpressionType.LessThanOrEqual => "<=",
                _ => throw new NotSupportedException($"Operator {nodeType} is not supported")
            };
        }

        /// <summary>
        /// Converts a PascalCase or camelCase string to snake_case.
        /// </summary>
        /// <param name="input">The input string.</param>
        /// <returns>The snake_case version of the string.</returns>
        public static string ToSnakeCase(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;

            var result = string.Empty;
            for (int i = 0; i < input.Length; i++)
            {
                if (char.IsUpper(input[i]) && i > 0)
                    result += "_";
                result += char.ToLower(input[i]);
            }
            return result;
        }
    }
}