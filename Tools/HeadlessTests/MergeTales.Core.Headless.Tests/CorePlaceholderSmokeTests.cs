using MergeTales.Core;
using NUnit.Framework;

namespace MergeTales.Tests.Headless
{
    /// <summary>
    /// Smoke coverage for whatever Core currently exposes on main.
    /// Expand with rule tests as Core lands types (see T3 follow-ups).
    /// </summary>
    public sealed class CorePlaceholderSmokeTests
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
