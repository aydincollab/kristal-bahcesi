// Köşeli, içten ışıyan kristal. Parça efektleri köşe rengiyle boyanır.
Shader "Grup25/Kristal"
{
    Properties
    {
        _Ana ("Ana renk", Color) = (0.1, 0.8, 0.9, 1)
        _Derin ("Dip rengi", Color) = (0.05, 0.15, 0.4, 1)
        _Kenar ("Kenar isigi", Color) = (0.7, 1, 1, 1)
        _Parilti ("Parilti", Range(0, 3)) = 0.3
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Ana; half4 _Derin; half4 _Kenar; half _Parilti;
        CBUFFER_END
        struct Giris { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 renk : COLOR; };
        struct Cikis { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 renk : COLOR; };
        Cikis vert(Giris i)
        {
            Cikis o;
            o.ws = TransformObjectToWorld(i.pos.xyz);
            o.cs = TransformWorldToHClip(o.ws);
            o.n = TransformObjectToWorldNormal(i.n);
            o.uv = i.uv; o.renk = i.renk;
            return o;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Cikis i) : SV_Target
            {
                half3 n = normalize(i.n);
                half3 v = normalize(GetWorldSpaceViewDir(i.ws));
                Light isik = GetMainLight();
                half yukseklik = saturate(i.uv.y);
                half3 ana = _Ana.rgb * i.renk.rgb;

                half yari = saturate(dot(n, isik.direction) * 0.5 + 0.5);
                half3 c = lerp(_Derin.rgb * i.renk.rgb, ana, smoothstep(0.0, 0.85, yukseklik)) * (0.35 + 0.85 * yari);

                // Yüzden yüze değişen kırılma hissi: arkadan süzülen ışık ve iç yansıma.
                half3 kir = refract(-v, n, 0.65);
                half ic = pow(saturate(sin(dot(kir, half3(7.1, 9.3, 5.7)) + i.ws.y * 40) * 0.5 + 0.5), 3);
                c += ana * ic * 0.45;

                half ndv = saturate(dot(n, v));
                half fres = pow(1 - ndv, 3);
                c += _Kenar.rgb * i.renk.rgb * fres * 0.8;
                half3 h = normalize(v + isik.direction);
                c += pow(saturate(dot(n, h)), 70) * 1.6;

                c += ana * _Parilti * (0.25 + 0.75 * yukseklik) * (0.6 + 0.4 * ic + fres);
                return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half frag(Cikis i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Cikis i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
