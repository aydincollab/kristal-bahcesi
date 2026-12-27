// Yumuşak ışık lekesi (_Halka = 0) veya genişleyen halka (_Halka = 1). Parçacıklar ve zemin parıltısı kullanır.
Shader "Grup25/Isilti"
{
    Properties
    {
        _Renk ("Renk", Color) = (1, 1, 1, 1)
        _Halka ("Halka", Range(0, 1)) = 0
        _Cekirdek ("Beyaz cekirdek", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Renk; half _Halka; half _Cekirdek;
            CBUFFER_END
            struct Giris { float4 pos : POSITION; float2 uv : TEXCOORD0; half4 renk : COLOR; };
            struct Cikis { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 renk : COLOR; };
            Cikis vert(Giris i) { Cikis o; o.cs = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; o.renk = i.renk; return o; }
            half4 frag(Cikis i) : SV_Target
            {
                half r = length(i.uv * 2 - 1);
                half leke = pow(saturate(1 - r), 2);
                half halka = smoothstep(0.6, 0.9, r) * smoothstep(1.0, 0.92, r);
                half4 c = _Renk * i.renk;
                c.rgb = lerp(c.rgb, max(c.r, max(c.g, c.b)).xxx, _Cekirdek * smoothstep(0.35, 0.0, r));
                c.a = saturate(c.a * lerp(leke, halka, _Halka));
                return c;
            }
            ENDHLSL
        }
    }
}
