using System.Collections;
using MergeTales.Core;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace MergeTales.Tests.PlayMode
{
    public sealed class PlayModeSmokeTests
    {
        [UnityTest]
        public IEnumerator CorePlaceholder_IsReachableFromPlayMode()
        {
            Assert.That(CorePlaceholder.Name, Is.EqualTo("MergeTales.Core"));
            yield return null;
        }
    }
}
