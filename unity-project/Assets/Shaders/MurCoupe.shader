// Mur (ou battant de porte) coupé net à une hauteur du monde : tout ce qui dépasse _CoupeY n'est pas dessiné.
// Sert aux murs bas de l'étage habillé (HabillageEtage) : le même modèle que les murs hauts, coupé à 1 m.
Shader "Monde/Mur coupe"
{
    Properties
    {
        _Color ("Couleur", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        _Glossiness ("Lissé", Range(0,1)) = 0.2
        _Metallic ("Métal", Range(0,1)) = 0
        _CoupeY ("Hauteur de coupe (monde)", Float) = 100000
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        LOD 200
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        half _Glossiness;
        half _Metallic;
        float _CoupeY;
        struct Input { float2 uv_MainTex; float3 worldPos; };
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            clip(_CoupeY - IN.worldPos.y);
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
