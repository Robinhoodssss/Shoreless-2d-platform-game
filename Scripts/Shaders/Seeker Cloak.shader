Shader "Shoreless/Seeker Cloak"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent"
               "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment CloakFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            fixed4 CloakFragment(v2f input) : SV_Target
            {
                fixed4 pixel = SampleSpriteTexture(input.texcoord);
                // The source uses purple pixels on the cloak, green on the face and gray on the boots.
                half cloak = step(pixel.g + .004, min(pixel.r, pixel.b));
                half brightness = saturate(max(pixel.r, pixel.b) * 1.16);
                pixel.rgb = lerp(pixel.rgb, brightness * input.color.rgb, cloak);
                pixel.a *= input.color.a;
                pixel.rgb *= pixel.a;
                return pixel;
            }
            ENDCG
        }
    }
}

