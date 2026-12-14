Shader "Gustline/Contact"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(float3 pos:POSITION,float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(pos);
                o.uv=uv*2-1;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half d=dot(i.uv,i.uv);
                return half4(.014,.022,.039,.65*exp(-3.7*d)*saturate(5-5*d));
            }
            ENDHLSL
        }
    }
}
