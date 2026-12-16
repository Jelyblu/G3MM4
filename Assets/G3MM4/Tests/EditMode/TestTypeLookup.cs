using System;
using System.Linq;
using NUnit.Framework;

namespace G3MM4.Tests
{
    internal static class TestTypeLookup
    {
        public static Type Find(string fullName)
        {
            Type type = AppDomain.CurrentDomain
                .GetAssemblies()
                .Select(assembly => assembly.GetType(fullName))
                .FirstOrDefault(candidate => candidate != null);

            Assert.NotNull(type, $"Could not find runtime type '{fullName}'.");
            return type;
        }
    }
}
