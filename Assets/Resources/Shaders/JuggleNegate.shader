// Flips whatever is underneath between the theme's two colours: background becomes
// ball colour, ball colour becomes background. Overlapping balls cancel out, so the
// overlap always reads clearly.
//
// For two colours A and B the flip is  x -> A + B - x. A + B can exceed 1, which a
// blend can't output directly, so it's done as (1 - x) and then + (A + B - 1), split
// into its positive and negative parts. Blending only: no screen grab.
Shader "Juggle/Negate"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Cull Off ZWrite Off ZTest Always Lighting Off
        ColorMask RGB

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _JuggleSumPos, _JuggleSumNeg;
        struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed a : TEXCOORD1; };
        v2f vert(appdata_full v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.uv = v.texcoord.xy;
            o.a = v.color.a;
            return o;
        }
        fixed cover(v2f i) { return tex2D(_MainTex, i.uv).a * i.a; }
        ENDCG

        Pass
        {
            Blend OneMinusDstColor OneMinusSrcColor
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag(v2f i) : SV_Target { return cover(i).xxxx; }
            ENDCG
        }
        Pass
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag(v2f i) : SV_Target { return cover(i) * _JuggleSumPos; }
            ENDCG
        }
        Pass
        {
            BlendOp RevSub
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag(v2f i) : SV_Target { return cover(i) * _JuggleSumNeg; }
            ENDCG
        }
    }
}
