using System.Collections;
using MergeTales.Core.Board;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace MergeTales.Tests.PlayMode
{
    public sealed class PlayModeSmokeTests
    {
        [UnityTest]
        public IEnumerator ContentId_IsReachableFromPlayMode()
        {
            Assert.That(ContentId.IsValid("item_a_01"), Is.True);
            yield return null;
        }
    }
}
