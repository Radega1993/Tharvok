using System.Collections;
using NUnit.Framework;
using Umbral.Presentation.Bootstrap;
using UnityEngine;
using UnityEngine.TestTools;

namespace Umbral.Tests.PlayMode
{
    public sealed class BrandIntroTests
    {
        [UnityTest]
        public IEnumerator MissingClip_SkipAfterDelay_EntersOnce()
        {
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Sprite still = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            var go = new GameObject("intro-test");
            BrandIntro intro = go.AddComponent<BrandIntro>();
            intro.Configure(null, still, true);
            int entered = 0;
            intro.Begin(() => entered++);

            yield return null;
            intro.Skip();
            yield return null;
            Assert.AreEqual(0, entered, "Skip before 0.6s must wait.");

            yield return new WaitForSecondsRealtime(0.7f);
            intro.Skip();
            yield return null;
            Assert.AreEqual(1, entered);
            intro.Begin(() => entered++);
            intro.Skip();
            yield return null;
            Assert.AreEqual(1, entered);

            Object.Destroy(go);
            Object.Destroy(texture);
        }
    }
}
