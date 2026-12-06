// Flammes des modèles de l'étage 1 (élémentaire, braseros) : texture palette (dégradé jaune -> rouge) émissive,
// sommets ondulés dans le temps, d'autant plus fort qu'ils sont haut dans l'objet (pied de la flamme fixe).
// La phase dépend de la position de l'objet : deux flammes voisines ne bougent pas ensemble.
Shader "Monde/Flamme ondulante"
{
    Properties
    {
        _MainTex ("Palette", 2D) = "white" {}
        _Color ("Teinte", Color) = (1,1,1,1)
        _EmissionColor ("Émission", Color) = (0.9,0.9,0.9,1)
        _Amplitude ("Amplitude (m par m de hauteur)", Float) = 0.12
        _Vitesse ("Vitesse", Float) = 6
        _Base ("Hauteur fixe", Float) = 0.15
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert noshadow nolightmap
        #pragma shader_feature _EMISSION
        sampler2D _MainTex;
        fixed4 _Color;
        half4 _EmissionColor;
        float _Amplitude, _Vitesse, _Base;

        struct Input { float2 uv_MainTex; };

        void vert(inout appdata_full v)
        {
            float3 o = unity_ObjectToWorld._m03_m13_m23;
            float phase = o.x * 1.7 + o.z * 2.3;
            float t = _Time.y * _Vitesse + phase;
            float h = max(0.0, v.vertex.y - _Base);
            v.vertex.x += _Amplitude * h * sin(t + v.vertex.y * 7.0);
            v.vertex.z += _Amplitude * 0.6 * h * cos(t * 1.3 + v.vertex.y * 5.0);
            v.vertex.y *= 1.0 + 0.06 * sin(t * 1.7);
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb * 0.3;
            o.Emission = c.rgb * _EmissionColor.rgb;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
