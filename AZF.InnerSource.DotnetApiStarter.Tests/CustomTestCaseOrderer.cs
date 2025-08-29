using System.Collections.Generic;
using System.Linq;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace AZF.InnerSource.DotnetApiStarter.Tests
{
    public class CustomTestCaseOrderer : ITestCaseOrderer
    {
        public IEnumerable<TTestCase> OrderTestCases<TTestCase>(IEnumerable<TTestCase> testCases) where TTestCase : ITestCase
        {
            // Order by the `OrderAttribute` or fallback to test method name
            return testCases.OrderBy(tc =>
            {
                var attr = tc.TestMethod.Method.GetCustomAttributes(typeof(TestCaseOrderAttribute)).FirstOrDefault();
                return attr == null ? int.MaxValue : attr.GetNamedArgument<int>("Order");
            });
        }
    }
}