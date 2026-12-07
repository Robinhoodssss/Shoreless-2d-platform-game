Shader "Shoreless/Checkpoint Runes"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _RuneColor ("Rune Color", Color) = (1, 0.29, 0.33, 1)
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _Flip ("Flip", Vector) = (1, 1, 1, 1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment RuneFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            half4 _RuneColor;

            fixed4 RuneFragment(v2f input) : SV_Target
            {
                fixed4 pixel = SampleSpriteTexture(input.texcoord);
                // The sprite sheet uses bright cyan for the runes and dark gray for the stone.
                half rune = step(0.5, min(pixel.g, pixel.b)) * (1.0 - step(0.25, pixel.r));
                pixel.rgb = lerp(pixel.rgb, _RuneColor.rgb * max(pixel.g, pixel.b), rune);
                return pixel * input.color;
            }
            ENDCG
        }
    }
}
