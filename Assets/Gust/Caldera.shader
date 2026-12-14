Shader "Gustline/Caldera"
{
    Properties
    {
        [MainColor] _BaseColor("Pigment",Color)=(1,1,1,1)
        _SurfaceID("Surface family",Float)=0
        _Radiance("Radiance",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _SurfaceID;
            float _Radiance;
        CBUFFER_END

        struct Vertex {float3 positionOS:POSITION; float3 normalOS:NORMAL;};
        struct Surface
        {
            float4 clip:SV_POSITION;
            float3 world:TEXCOORD0;
            float3 normal:TEXCOORD1;
        };

        Surface vert(Vertex v)
        {
            Surface o;
            float3 p=TransformObjectToWorld(v.positionOS);
            if (_SurfaceID==5)
            {
                float gust=sin(7.4*p.x-3.8*_Time.y)+.36*sin(11.2*p.x-5.2*_Time.y);
                float travel=saturate((p.x-5.64)*1.3);
                p.y+=.075*travel*gust;
                p.z+=.13*travel*gust;
            }
            o.world=p;
            o.clip=TransformWorldToHClip(p);
            o.normal=TransformObjectToWorldNormal(v.normalOS);
            return o;
        }

        float hash(float2 uv)
        {
            float3 q=frac(float3(uv.xyx)*float3(.1031,.11369,.13787));
            q+=dot(q,q.yzx+19.19);
            return frac((q.x+q.y)*q.z);
        }
        float stone(float2 uv)
        {
            float2 n=floor(uv),f=frac(uv);
            f=f*f*(3-2*f);
            return lerp(lerp(hash(n),hash(n+float2(1,0)),f.x),
                        lerp(hash(n+float2(0,1)),hash(n+1),f.x),f.y);
        }
        ENDHLSL

        Pass
        {
            Name "CalderaForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment lit
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            half4 lit(Surface i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 p=i.world;
                half3 n=normalize(i.normal)*IS_FRONT_VFACE(face,1,-1);
                Light sun=GetMainLight(TransformWorldToShadowCoord(p));
                half3 v=GetWorldSpaceNormalizeViewDir(p);
                float2 q=float2(p.x+.31*p.z,p.y+.82*p.z-.29*p.x);
                float cloud=stone(q*2.7);
                float chip=stone(q*14.3+cloud*2);
                float grit=stone(q*53);
                float relief=cloud*.43+chip*.35+grit*.22;
                half metal=_SurfaceID==1;
                half gem=_SurfaceID==2;
                half leaf=_SurfaceID==3;
                half3 base=_BaseColor.rgb;
                half cavity=1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    cavity=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.clip)).indirectAmbientOcclusion;
                #endif
                half under=saturate(-p.y*1.28);
                half3 skylight=lerp(half3(.18,.235,.35),half3(.52,.62,.77),saturate(n.y*.52+.52));
                skylight*=lerp(1,.45,under);
                half3 light=skylight+sun.color*sun.shadowAttenuation*saturate(dot(n,sun.direction))*.92;
                half3 h=SafeNormalize(v+sun.direction);
                half spec=pow(saturate(dot(h,n)),lerp(23,63,metal))*sun.shadowAttenuation;
                half edge=pow(1-saturate(dot(n,v)),3);
                // Abrasion follows the model in world space. Chips draw a much
                // quieter pattern on distant vegetation than on the dressed stone.
                half erode=smoothstep(.255,.55,relief);
                base*=lerp(.57,1.17,erode)*(.83+grit*.36);
                if (_SurfaceID==0)
                {
                    float vein=abs(frac(q.y*4.1+cloud*.93+chip*.28)-.5);
                    base*=1-.17*(1-smoothstep(.016,.061,vein));
                    base=lerp(base,base*half3(.36,.66,.39),.69*(1-smoothstep(.11,.32,cloud))*chip);
                }
                if (metal)
                {
                    float fresnel=pow(abs(n.y*.73+n.x*.47+.15),3);
                    base=lerp(base,half3(.034,.181,.163),.48*(1-smoothstep(.13,.32,relief)));
                    light+=.055+fresnel*.84;
                    light*=.87+.27*chip;
                }
                half3 c=base*light;
                c+=spec*sun.color*(.062+metal*.92+gem*.72);
                c+=edge*(.045+.21*metal)*half3(.55,.81,1);
                c+=metal*base*.24*abs(sin(n.x*4.0+2*n.z+relief*1.3));
                c*=cavity;
                if (p.y<-.25 && metal)
                {
                    // The front escutcheon sits in the shade of the cornice.
                    c*=lerp(.51,.92,smoothstep(.44,1.73,-p.y));
                    c+=half3(.055,.09,.136)*saturate(n.y)*under;
                    c+=base*.34*pow(saturate(dot(n,normalize(float3(-.23,.45,-1)))),16);
                }
                if (leaf) c+=base*(.11+.44*saturate(-dot(n,sun.direction)));
                if (gem)
                {
                    float band=pow(saturate(.5+.5*cos(5*p.y+3*p.x+2.4*cloud+_Time.y*.81)),6);
                    c+=base*(.35+.3*chip)+half3(.07,.61,.99)*(.48*edge+band*.25);
                }
                // Low reflected light on the underside near the regulator.
                float d=length(p-float3(0,-1.53,-2.38));
                c+=half3(.007,.064,.11)*saturate(1.0-d*.84);
                c+=_BaseColor.rgb*(_Radiance*(.91+.09*sin(_Time.y*2.1+p.x*1.3)));
                return half4(c,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment depthNormal
            half4 depthNormal(Surface i, FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target
            {
                return half4(normalize(i.normal)*IS_FRONT_VFACE(face,1,-1),0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            Cull Back
            HLSLPROGRAM
            #pragma vertex caster
            #pragma fragment blank
            float3 _LightDirection;
            float4 caster(Vertex v):SV_POSITION
            {
                Surface s=vert(v);
                return TransformWorldToHClip(ApplyShadowBias(s.world,s.normal,_LightDirection));
            }
            half4 blank():SV_Target {return 0;}
            ENDHLSL
        }
    }
}
