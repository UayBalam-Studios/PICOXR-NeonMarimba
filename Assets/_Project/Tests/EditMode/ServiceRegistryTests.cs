using System;
using NUnit.Framework;
using UayBalam.NeonMarimba.Core;

namespace UayBalam.NeonMarimba.Tests
{
    public class ServiceRegistryTests
    {
        sealed class FakeService
        {
        }

        [Test]
        public void Register_Get_ReturnsSame()
        {
            var registry = new ServiceRegistry();
            var service = new FakeService();

            registry.Register(service);

            Assert.AreSame(service, registry.Get<FakeService>());
        }

        [Test]
        public void Register_Duplicate_Throws()
        {
            var registry = new ServiceRegistry();
            registry.Register(new FakeService());

            Assert.Throws<InvalidOperationException>(() => registry.Register(new FakeService()));
        }

        [Test]
        public void TryGet_Missing_False()
        {
            var registry = new ServiceRegistry();

            Assert.IsFalse(registry.TryGet(out FakeService service));
            Assert.IsNull(service);
        }
    }
}
