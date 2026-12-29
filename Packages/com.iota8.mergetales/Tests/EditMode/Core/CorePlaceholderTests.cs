using MergeTales.Core;
using NUnit.Framework;

namespace MergeTales.Tests.Core
{
    public sealed class CorePlaceholderTests
    {
        [Test]
        public void CorePlaceholder_ExposesExpectedName()
        {
            Assert.That(CorePlaceholder.Name, Is.EqualTo("MergeTales.Core"));
        }

        [Test]
        public void CorePlaceholder_ExposesSkeletonVersion()
        {
            Assert.That(CorePlaceholder.SkeletonVersion, Is.EqualTo("0.0.1"));
        }
    }
}
