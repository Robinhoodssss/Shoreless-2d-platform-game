Shader "Shoreless/Tower Ending Warp"
{
    Properties
    {
        [PerRendererData] _MainTex ("Tower camera texture", 2D) = "black" {}
        _Warp ("Warp", Range(0, 1)) = 0
        _Dark ("Dark", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct VertexInput { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Varying { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Warp, _Dark;

            Varying vert(VertexInput v)
            {
                Varying o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(Varying i) : SV_Target
            {
                float aspect = _MainTex_TexelSize.z / _MainTex_TexelSize.w;
                float2 p = (i.uv - .5) * float2(aspect, 1);
                float r = length(p);
                float turn = _Warp * (.85 - .8 * r);
                float s, c;
                sincos(turn, s, c);
                p = float2(c * p.x - s * p.y, s * p.x + c * p.y);
                p *= 1 + _Warp * (.17 + .34 * r);
                p.x += _Warp * .075 * sin(p.y * 23 + _Warp * 7);
                p.y += _Warp * .030 * sin(p.x * 15 - _Warp * 5);
                float2 uv = p / float2(aspect, 1) + .5;
                float2 edge = min(uv, 1 - uv);
                float bounds = lerp(1, smoothstep(0, .055, min(edge.x, edge.y)), _Warp);
                float shift = _Warp * .007;
                fixed3 rgb = tex2D(_MainTex, uv).rgb;
                rgb.r = tex2D(_MainTex, uv + float2(shift, 0)).r;
                rgb.b = tex2D(_MainTex, uv - float2(shift, 0)).b;
                return fixed4(rgb * bounds * (1 - _Dark), 1);
            }
            ENDCG
        }
    }
}
