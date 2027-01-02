// Vertex colour carries the model's own colours, its alpha the baked soft shadow; TEXCOORD3.x says what the surface is. A mesh with
// none of these (a cube, a sphere) is drawn in _Color alone.
Shader "BattleSim/LowPoly"
{
    Properties
    {
        [MainColor] _Color ("Colour", Color) = (1, 1, 1, 1)
        _Coat ("Coat (alpha: how much)", Color) = (0, 0, 0, 0)
        _Flash ("Flash of a blow", Range(0, 1)) = 0
        _Skin ("Tint of the skin, linear", Vector) = (1, 1, 1, 1)
        _Hair ("Tint of the hair, linear", Vector) = (1, 1, 1, 1)
        _Fade ("Seen through", Range(0, 1)) = 1
        _Pool ("Water: 0 the sea, 1 a pool, 2 lava, 3-8 seas of their own", Range(0, 8)) = 0
        [HideInInspector] _Src ("Blend: its own", Float) = 1
        [HideInInspector] _Dst ("Blend: what is behind", Float) = 0
        [HideInInspector] _Write ("Hides what is behind", Float) = 1
    }

    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal": "12.0" }
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "LowPolyLook.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float4 _Coat;
            float _Flash;
            float4 _Skin;
            float4 _Hair;
            float _Fade;
            float _Pool;
        CBUFFER_END
        struct Input
        {
            float4 place : POSITION;
            float3 normal : NORMAL;
            float4 colour : COLOR;
            float2 kind : TEXCOORD3;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Off
            Blend [_Src] [_Dst]
            ZWrite [_Write]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_local_fragment _ _FADE_ON _WATER_ON _VEIL_ON
            #pragma multi_compile_instancing

            struct Mid
            {
                float4 clip : SV_POSITION;
                float4 colour : TEXCOORD0;
                float4 normal : TEXCOORD1; // w: the sun left by the clouds
                float4 world : TEXCOORD2;
            };

            Mid Vert(Input i)
            {
                Mid o;
                UNITY_SETUP_INSTANCE_ID(i);
                float kind = i.kind.x; float3 kin = BsKin(kind, _Skin.rgb, _Hair.rgb);
                o.world = float4(BsWind(TransformObjectToWorld(i.place.xyz), i.kind.y, _Time.y), kind);
                o.normal = float4(TransformObjectToWorldNormal(i.normal), BsClouds(o.world.xz, _Time.y));
                o.clip = TransformWorldToHClip(o.world.xyz);
                o.colour = float4(BsSered(BsLinear(i.colour.rgb) * kin, o.world.xyz, i.kind.y), i.colour.a);
                return o;
            }

            half4 Frag(Mid i) : SV_Target
            {
            #ifdef _FADE_ON
                clip(_Fade - BsDots(i.clip.xy));
            #endif
            #ifdef _VEIL_ON
                clip(BsVeil(i.world.xyz, GetCameraPositionWS()) - BsDots(i.clip.xy));
            #endif
                float3 v = normalize(GetWorldSpaceViewDir(i.world.xyz)); float seen = 1;
            #ifdef _WATER_ON
                float3 c = BsWater(BsProp(_Color.rgb) * lerp(float3(1, 1, 1), i.colour.rgb, step(0.5, _Pool) * step(_Pool, 2.5)), i.world.xyz, v, GetMainLight().direction, _Time.y, _Pool, i.colour.a);
            #else
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world.xyz));
                float3 a = i.colour.rgb * BsProp(_Color.rgb);
                float px = length(fwidth(i.world.xz)); if (abs(i.world.w - 4.0) < 0.5) a = BsTurf(a, i.world.xz, distance(i.world.xyz, GetCameraPositionWS()), px);
                float3 n = normalize(i.normal.xyz);
                if (i.world.w > 6.5) seen = BsMist(n, i.colour.a, i.world.w, v, i.world.y); else if (abs(i.world.w - 4.0) > 0.5) n = BsTurn(n, v, i.world.xyz);
                float3 c = BsLook(a, i.colour.a * BsFoot(i.world.xyz, n, i.world.w), i.world.w, n, v, sun.direction, sun.shadowAttenuation * i.normal.w, BsHeld(_Coat, i.world.xyz, n, v), step(abs(_Coat.a - 0.94), 0.02), _Flash, BsTrodden(i.world.xyz, n)) * BsBrink(i.world.xyz, n, v, i.world.w, distance(i.world.xyz, GetCameraPositionWS()));
                if (abs(i.world.w - 3.0) < 0.5) return half4(BsSky(c), 1);
                if (_BsFallen.y > 0.0 && abs(i.world.w - 4.0) < 0.5) c = BsPuddles(c, i.world.xyz, n, v, _Time.y);
            #endif
                return half4(BsOut(BsFar(c, i.world.xyz, GetCameraPositionWS())), seen);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            float3 _LightDirection;

            float4 Vert(Input i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 p = TransformWorldToHClip(ApplyShadowBias(BsWind(TransformObjectToWorld(i.place.xyz), i.kind.y, _Time.y), TransformObjectToWorldNormal(i.normal), _LightDirection));
            #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
            #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return p;
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            float4 Vert(Input i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformWorldToHClip(BsWind(TransformObjectToWorld(i.place.xyz), i.kind.y, _Time.y)); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Mid { float4 clip : SV_POSITION; float3 normal : TEXCOORD0; };
            Mid Vert(Input i) { Mid o; UNITY_SETUP_INSTANCE_ID(i); o.clip = TransformWorldToHClip(BsWind(TransformObjectToWorld(i.place.xyz), i.kind.y, _Time.y)); o.normal = TransformObjectToWorldNormal(i.normal); return o; }
            half4 Frag(Mid i) : SV_Target { return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }

    // the same for a project without URP
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Cull Off
            Blend [_Src] [_Dst]
            ZWrite [_Write]
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_local_fragment _ _FADE_ON _WATER_ON _VEIL_ON
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "LowPolyLook.hlsl"
            float4 _Color;
            float4 _Coat;
            float _Flash;
            float4 _Skin;
            float4 _Hair;
            float _Fade;
            float _Pool;

            struct Input { float4 vertex : POSITION; float3 normal : NORMAL; float4 colour : COLOR; float2 kind : TEXCOORD3; };
            struct Mid { float4 pos : SV_POSITION; float4 colour : TEXCOORD0; float4 normal : TEXCOORD1; float4 world : TEXCOORD2; SHADOW_COORDS(3) };

            Mid Vert(Input v)
            {
                Mid o;
                UNITY_INITIALIZE_OUTPUT(Mid, o);
                float kind = v.kind.x; float3 kin = BsKin(kind, _Skin.rgb, _Hair.rgb);
                o.world = float4(BsWind(mul(unity_ObjectToWorld, v.vertex).xyz, v.kind.y, _Time.y), kind);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world.xyz, 1));
                o.normal = float4(UnityObjectToWorldNormal(v.normal), BsClouds(o.world.xz, _Time.y));
                o.colour = float4(BsSered(BsLinear(v.colour.rgb) * kin, o.world.xyz, v.kind.y), v.colour.a);
                TRANSFER_SHADOW(o);
                return o;
            }

            fixed4 Frag(Mid i) : SV_Target
            {
            #ifdef _FADE_ON
                clip(_Fade - BsDots(i.pos.xy));
            #endif
            #ifdef _VEIL_ON
                clip(BsVeil(i.world.xyz, _WorldSpaceCameraPos) - BsDots(i.pos.xy));
            #endif
                float3 v = normalize(_WorldSpaceCameraPos - i.world.xyz), l = normalize(_WorldSpaceLightPos0.xyz); float seen = 1;
            #ifdef _WATER_ON
                float3 c = BsWater(BsProp(_Color.rgb) * lerp(float3(1, 1, 1), i.colour.rgb, step(0.5, _Pool) * step(_Pool, 2.5)), i.world.xyz, v, l, _Time.y, _Pool, i.colour.a);
            #else
                float3 a = i.colour.rgb * BsProp(_Color.rgb);
                float px = length(fwidth(i.world.xz)); if (abs(i.world.w - 4.0) < 0.5) a = BsTurf(a, i.world.xz, distance(i.world.xyz, _WorldSpaceCameraPos), px);
                float3 n = normalize(i.normal.xyz);
                if (i.world.w > 6.5) seen = BsMist(n, i.colour.a, i.world.w, v, i.world.y); else if (abs(i.world.w - 4.0) > 0.5) n = BsTurn(n, v, i.world.xyz);
                float3 c = BsLook(a, i.colour.a * BsFoot(i.world.xyz, n, i.world.w), i.world.w, n, v, l, SHADOW_ATTENUATION(i) * i.normal.w, BsHeld(_Coat, i.world.xyz, n, v), step(abs(_Coat.a - 0.94), 0.02), _Flash, BsTrodden(i.world.xyz, n)) * BsBrink(i.world.xyz, n, v, i.world.w, distance(i.world.xyz, _WorldSpaceCameraPos));
                if (abs(i.world.w - 3.0) < 0.5) return fixed4(BsSky(c), 1);
                if (_BsFallen.y > 0.0 && abs(i.world.w - 4.0) < 0.5) c = BsPuddles(c, i.world.xyz, n, v, _Time.y);
            #endif
                return fixed4(BsOut(BsFar(c, i.world.xyz, _WorldSpaceCameraPos)), seen);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
