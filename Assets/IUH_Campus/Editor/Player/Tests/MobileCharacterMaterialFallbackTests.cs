#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class MobileCharacterMaterialFallbackTests
{
    private Material source;
    private Material fallback;
    private Texture2D texture;

    [TearDown]
    public void TearDown()
    {
        if (source != null) UnityEngine.Object.DestroyImmediate(source);
        if (fallback != null) UnityEngine.Object.DestroyImmediate(fallback);
        if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
    }

    [Test]
    public void FallbackPreservesCharacterTextureColorAndAlphaClip()
    {
        var mtoon = Shader.Find("VRM10/Universal Render Pipeline/MToon10");
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        Assert.That(mtoon, Is.Not.Null);
        Assert.That(lit, Is.Not.Null);

        source = new Material(mtoon);
        texture = new Texture2D(2, 2);
        source.SetTexture("_MainTex", texture);
        source.SetColor("_Color", new Color(.8f, .7f, .6f, 1f));
        source.SetFloat("_AlphaMode", 1f);
        source.SetFloat("_Cutoff", .42f);
        source.SetFloat("_M_CullMode", 0f);
        source.SetFloat("_TransparentWithZWrite", 0f);

        var fallbackType = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType("IUHCampus.Guardian.Visual.IUHMobileCharacterMaterialFallback"))
            .First(type => type != null);
        var method = fallbackType.GetMethod(
            "CreateFallbackMaterial", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.That(method, Is.Not.Null);
        fallback = (Material)method.Invoke(null, new object[] { source, lit });

        Assert.That(fallback.shader, Is.SameAs(lit));
        Assert.That(fallback.GetTexture("_BaseMap"), Is.SameAs(texture));
        Assert.That(fallback.GetColor("_BaseColor"), Is.EqualTo(source.GetColor("_Color")));
        Assert.That(fallback.GetFloat("_AlphaClip"), Is.EqualTo(1f));
        Assert.That(fallback.GetFloat("_Cutoff"), Is.EqualTo(.42f).Within(.001f));
        Assert.That(fallback.GetFloat("_ZWrite"), Is.EqualTo(1f));
        Assert.That(fallback.IsKeywordEnabled("_ALPHATEST_ON"), Is.True);
    }
}
#endif
