using NUnit.Framework;
using UayBalam.NeonMarimba.Core;

namespace UayBalam.NeonMarimba.Tests
{
    public class SmokeTests
    {
        [Test]
        public void RuntimeAssembly_Loads()
        {
            Assert.IsNotNull(typeof(AssemblyMarker));
        }
    }
}
