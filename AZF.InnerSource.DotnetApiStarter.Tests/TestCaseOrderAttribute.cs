using System;

namespace AZF.InnerSource.DotnetApiStarter.Tests
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class TestCaseOrderAttribute : Attribute
    {
        public int Order { get; }

        public TestCaseOrderAttribute(int order)
        {
            Order = order;
        }
    }
}