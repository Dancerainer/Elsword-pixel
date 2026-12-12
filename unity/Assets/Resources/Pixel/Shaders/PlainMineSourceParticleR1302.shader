Shader "ElswordPixel/PlainMineSourceParticleR1302" {
 Properties {
  [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
  _Color ("Tint", Color) = (1,1,1,1)
  [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
  [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
  [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
  [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
  [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source blend", Float) = 5
  [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination blend", Float) = 7
  [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth", Float) = 4
 }
 SubShader {
  Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"}
  Cull Off Lighting Off ZWrite Off ZTest [_ZTest]
  Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex SpriteVert
   #pragma fragment PlainMineFragment
   #pragma target 2.0
   #pragma multi_compile_instancing
   #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
   #include "UnitySprites.cginc"
   fixed4 PlainMineFragment(v2f input):SV_Target {return SampleSpriteTexture(input.texcoord)*input.color;}
   ENDCG
  }
 }
}
