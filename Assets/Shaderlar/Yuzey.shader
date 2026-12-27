// Algılanan zemini düz sarı yerine nabız gibi atan ışık noktalarıyla gösterir.
Shader "Grup25/Yuzey"
{
    Properties
    {
        _Renk ("Renk", Color) = (0.2, 0.9, 1, 1)
        _Aralik ("Nokta araligi (m)", Float) = 0.06
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Renk; float _Aralik;
            CBUFFER_END
            float _YuzeyGucu; // EfektYoneticisi ayarlar: ilk kristalden sonra zemin sakinleşir.
            struct Cikis { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            Cikis vert(float4 pos : POSITION) { Cikis o; o.ws = TransformObjectToWorld(pos.xyz); o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 frag(Cikis i) : SV_Target
            {
                float2 p = i.ws.xz / _Aralik;
                float satir = floor(p.y / 0.866);
                p.x += 0.5 * fmod(abs(satir), 2.0);
                float2 h = float2(frac(p.x) - 0.5, (frac(p.y / 0.866) - 0.5) * 0.866);
                float d = length(h);
                float uzak = distance(i.ws.xz, _WorldSpaceCameraPos.xz);
                float dalga = pow(saturate(sin(uzak * 7.0 - _Time.y * 2.2) * 0.5 + 0.5), 4);
                float yaricap = 0.07 + 0.09 * dalga;
                float kenar = fwidth(d) + 0.02;
                float nokta = 1 - smoothstep(yaricap, yaricap + kenar, d);
                half a = 0.07 + nokta * (0.35 + 0.6 * dalga) + dalga * 0.08;
                return half4(_Renk.rgb * (0.8 + dalga * 0.9), saturate(a * _YuzeyGucu));
            }
            ENDHLSL
        }
    }
}
