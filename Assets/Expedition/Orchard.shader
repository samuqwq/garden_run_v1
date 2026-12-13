Shader "GardenRun/Orchard"
{
 Properties {
    _BaseMap ("Detail", 2D) = "white" {}
    _Detail ("Grain", Float) = 0
    _Gloss ("Shell gloss", Float) = 0
    _Flow ("Ripple speed", Float) = 0
    _Glow ("Emission", Float) = 0
    _Opacity ("Opacity", Float) = 1
    _Surface ("Surface treatment", Float) = 0
    _Depth ("Write depth", Float) = 1
 }
 SubShader {
    Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
    Pass {
        Tags {"LightMode"="UniversalForwardOnly"}
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite [_Depth]
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
        #pragma multi_compile_fragment _ _SHADOWS_SOFT
        #pragma multi_compile_fog
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
        float _Detail, _Gloss, _Flow, _Glow, _Opacity, _Depth, _Surface;
        CBUFFER_END
        struct V {float4 pos:POSITION; half4 color:COLOR; float3 n:NORMAL;};
        struct P {float4 pos:SV_POSITION; float3 world:TEXCOORD0; half4 color:COLOR; float3 n:TEXCOORD1; float fog:TEXCOORD2;};
        P vert(V a) {
            P o;
            o.world = TransformObjectToWorld(a.pos.xyz);
            o.pos = TransformWorldToHClip(o.world);
            o.color=a.color;
            o.n=TransformObjectToWorldNormal(a.n);
            o.fog=ComputeFogFactor(o.pos.z);
            return o;
        }
        half4 frag(P p, bool front : SV_IsFrontFace):SV_Target {
            float3 n = SafeNormalize(p.n)*(front?1:-1);
            float3 v = GetWorldSpaceNormalizeViewDir(p.world);
            Light sun = GetMainLight(TransformWorldToShadowCoord(p.world));
            float3 lightDir = sun.direction;
            half3 albedo=p.color.rgb;
            float2 uv=(p.world.xz+float2(.43,1)*p.world.y)*.32;
            if (_Flow != 0) {
                float shore=saturate(albedo.r*1.78);
                float deep=.5+.25*sin(uv.y*2.2+sin(uv.x*2))+.25*cos(uv.x*2.7+uv.y);
                albedo=lerp(half3(.024,.095,.14),albedo*.58,deep*.6+.34);
                albedo=lerp(albedo,half3(.125,.22,.16),shore*.74);
                uv.x -= _Time.y*_Flow;
                uv.y += .033*sin(uv.x*7+_Time.y);
                float w=sin(uv.y*39+sin(uv.x*11)*2+_Time.y*2);
                n=normalize(n+float3(w*.13,0,cos(uv.x*44)*.14));
                albedo+=.049*pow(saturate(w),9)*saturate(sin(uv.x*8+uv.y*12));
            }
            if (_Detail > 0) {
                half3 grain=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb;
                half g=dot(grain,half3(.25,.6,.15));
                albedo*=lerp(1,clamp(.38+g*4,.46,1.7),_Detail);
            }
            if (_Surface > .5) {
                // Bring the green of the canopy toward the ochre of the soil.
                float green=saturate((p.color.g-p.color.r)*6);
                float lum=dot(albedo,half3(.23,.65,.12));
                albedo=lerp(albedo,lum.xxx,.26*green)*lerp(.85,.59,green);
                if (_Surface > 1.5) {
                    float moisture=saturate(1-p.world.y*4)*saturate((.13-abs(p.color.r-.25))*8);
                    albedo*=1-.36*moisture;
                }
            }
            half d=saturate(dot(n,lightDir)*.78+.22);
            half3 ambient=half3(.32,.29,.28)+saturate(n.y)*.11+SampleSH(n)*.36;
            half3 l=sun.color*(.24+.76*sun.shadowAttenuation);
            half spec=pow(saturate(dot(n,SafeNormalize(v+lightDir))),46);
            half rim=pow(1-saturate(dot(n,v)),4);
            half3 c=albedo*(ambient+l*d+_Glow)+_Gloss*(spec*l+.14*rim);
            return half4(MixFog(c,p.fog),_Opacity);
        }
        ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
