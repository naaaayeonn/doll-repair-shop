Shader "DollShop/UI/CctvNoise"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Strength ("Noise", Range(0,1)) = 0.15
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            float _Strength;
            Output vert(Input v) { Output o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
            fixed4 frag(Output i):SV_Target
            {
                float frame=floor(_Time.y*18);
                float noise=frac(sin(dot(floor(i.uv*float2(640,360)),float2(12.9898,78.233))+frame)*43758.5453);
                float scan=step(.55,frac(i.uv.y*180));
                float band=pow(saturate(1-abs(i.uv.y-frac(_Time.y*.11))*12),8);
                return fixed4(noise*.7,noise*.83,noise*.76,(_Strength*(.12+noise*.28)+scan*.07+band*.09)*i.color.a);
            }
            ENDCG
        }
    }
}
