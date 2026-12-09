// Même rendu que le shader Standard (métallique) pour les modèles maison texturés par la palette (Palette.mat,
// PaletteEnnemi.mat), y compris quand la caméra est en deferred (Demo_Etage1).
// Pourquoi : ces matériaux coupent les reflets (Specular Highlights et Reflections décochés). Le Standard en
// deferred ignore ces deux réglages et rendrait statues, tapis, ennemis plus brillants. Ici, en deferred :
// - G-buffer : couleur spéculaire nulle, donc les lumières n'ajoutent que la diffuse (= reflets coupés) ;
// - émission : la lumière indirecte calculée exactement comme en forward (ambiance + reflet indirect uniforme
//   unity_IndirectSpecColor quand les reflets sont coupés).
Shader "Monde/Palette"
{
    Properties
    {
        _Color ("Couleur", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0, 1)) = 0.5
        [Gamma] _Metallic ("Metallic", Range(0, 1)) = 0
        _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _Lueur ("Lueur (émission = couleur de la palette x)", Range(0, 4)) = 0
        [ToggleOff] _SpecularHighlights ("Specular Highlights", Float) = 1
        [ToggleOff] _GlossyReflections ("Reflections", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 300

        CGPROGRAM
        #pragma surface surf Palette fullforwardshadows exclude_path:prepass
        #pragma shader_feature_local _SPECULARHIGHLIGHTS_OFF
        #pragma shader_feature_local _GLOSSYREFLECTIONS_OFF
        #pragma shader_feature_local _EMISSION
        #pragma target 3.0
        #include "UnityPBSLighting.cginc"

        sampler2D _MainTex;
        fixed4 _Color;
        half _Glossiness;
        half _Metallic;
        half4 _EmissionColor;
        half _Lueur;

        struct Input { float2 uv_MainTex; };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = c.a;
            #if defined(_EMISSION)
            o.Emission = _EmissionColor.rgb + c.rgb * _Lueur;
            #endif
        }

        // Forward : exactement le Standard.
        inline half4 LightingPalette (SurfaceOutputStandard s, half3 viewDir, UnityGI gi)
        {
            return LightingStandard(s, viewDir, gi);
        }

        inline void LightingPalette_GI (SurfaceOutputStandard s, UnityGIInput data, inout UnityGI gi)
        {
            LightingStandard_GI(s, data, gi);
        }

        // Deferred : voir l'en-tête.
        inline half4 LightingPalette_Deferred (SurfaceOutputStandard s, half3 viewDir, UnityGI gi,
                                               out half4 outGBuffer0, out half4 outGBuffer1, out half4 outGBuffer2)
        {
            half oneMinusReflectivity;
            half3 specColor;
            s.Albedo = DiffuseAndSpecularFromMetallic(s.Albedo, s.Metallic, specColor, oneMinusReflectivity);

            UnityIndirect indirect = gi.indirect;
            #if defined(_GLOSSYREFLECTIONS_OFF)
            indirect.specular = unity_IndirectSpecColor.rgb * s.Occlusion;
            #endif
            UnityLight aucune;
            aucune.color = 0;
            aucune.dir = half3(0, 1, 0);
            half4 indirecte = UNITY_BRDF_PBS(s.Albedo, specColor, oneMinusReflectivity, s.Smoothness, s.Normal, viewDir, aucune, indirect);

            UnityStandardData data;
            data.diffuseColor = s.Albedo;
            data.occlusion = s.Occlusion;
            #if defined(_SPECULARHIGHLIGHTS_OFF)
            data.specularColor = 0;
            #else
            data.specularColor = specColor;
            #endif
            data.smoothness = s.Smoothness;
            data.normalWorld = s.Normal;
            UnityStandardDataToGbuffer(data, outGBuffer0, outGBuffer1, outGBuffer2);

            return half4(s.Emission + indirecte.rgb, 1);
        }
        ENDCG
    }
    FallBack "Legacy Shaders/VertexLit"
}
