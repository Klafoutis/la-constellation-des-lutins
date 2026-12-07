// Roche pleine autour des salles (BrouillardEtage) : dessinée en premier, avec une profondeur placée tout au
// fond (juste avant le plan lointain). Tout ce qui est affiché ensuite (sols, murs, décor, lutins, ennemis) est
// plus proche et passe donc par-dessus, alors qu'un ciel (skybox) ne la recouvre pas. On voit la scène, et
// tout ce qui n'est pas la scène est de la pierre. Couleur unie, sans lumière ni ombre.
Shader "Monde/Roche (fond)"
{
    Properties
    {
        _Color ("Couleur", Color) = (0.11, 0.105, 0.12, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Pass
        {
            ZWrite On
            // LEqual : en forward elle est dessinée en premier (tout passe) ; en deferred elle vient après
            // les objets opaques et ne remplit que le fond, là où rien n'est dessiné.
            ZTest LEqual
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            fixed4 _Color;

            struct v2f
            {
                float4 pos : SV_POSITION;
                UNITY_FOG_COORDS(0)
            };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                UNITY_TRANSFER_FOG(o, o.pos); // avant de repousser la profondeur
                #if defined(UNITY_REVERSED_Z)
                o.pos.z = o.pos.w * 1e-5;
                #else
                o.pos.z = o.pos.w * (1 - 1e-5);
                #endif
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = _Color;
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
}
