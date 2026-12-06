// Sprite shader za efekat Monohromija ("gradient map" po svetlini).
// Svetlina originalnog piksela bira boju iz rampe:
//   crno     -> _DarkColor  (skoro crna teal)
//   _MidPos  -> _TealColor  (boja efekta, npr. #32808C)
//   belo     -> _LightColor (svetla verzija)
// Oblik, ivice i detalji ostaju isti (menja se samo boja). Isto vazi za svaki sprite.
// Zasnovan na Unity "Sprites/Default" shaderu, pa radi i u URP 2D rendereru (bez 2D svetla).
Shader "Gorila/TealSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TealColor ("Boja efekta (sredina)", Color) = (0.196, 0.502, 0.549, 1)
        _DarkColor ("Najtamnija verzija", Color) = (0.035, 0.067, 0.075, 1)
        _LightColor ("Najsvetlija verzija", Color) = (0.8, 0.918, 0.945, 1)
        _MidPos ("Na kojoj svetlini originala je boja efekta (0..1)", Float) = 0.43
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            fixed4 _TealColor;
            fixed4 _DarkColor;
            fixed4 _LightColor;
            float _MidPos;

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 c = SampleSpriteTexture(IN.texcoord) * IN.color;

                // svetlina originalnog piksela (0 = crno, 1 = belo)
                float t = saturate(dot(c.rgb, float3(0.299, 0.587, 0.114)));
                float mp = clamp(_MidPos, 0.05, 0.95);

                float3 lowPart = lerp(_DarkColor.rgb, _TealColor.rgb, t / mp);
                float3 highPart = lerp(_TealColor.rgb, _LightColor.rgb, (t - mp) / (1.0 - mp));
                float3 col = (t < mp) ? lowPart : highPart;

                return fixed4(col * c.a, c.a);
            }
        ENDCG
        }
    }
}
