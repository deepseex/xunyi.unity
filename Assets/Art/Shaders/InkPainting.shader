// 水墨国风后处理：勾线（深度+法线 Sobel）+ 墨色分阶 + 宣纸留白 + 纸纹 + 晕影。
// 作为可切换后处理层接入 URP，不替换任何现有材质。
Shader "Hidden/Xunyi/InkPainting"
{
    Properties
    {
        _MainTex ("Scene Color", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off

        Pass
        {
            Name "InkPainting"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ INK_DEPTH_ONLY
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            TEXTURE2D(_MainTex);        SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            float _InkStrength, _InkLineStrength, _InkLineThickness, _InkWash, _InkPaper, _InkWashSteps;
            float _InkContrast, _InkWhite, _InkVignette;
            float4 _InkColor, _PaperColor;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                return o;
            }

            float LinearDepth(float2 uv)
            {
                return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
            }

            // 深度 + 法线 Sobel：抓建筑轮廓、飞檐折面、角色剪影
            float Edge(float2 uv)
            {
                float2 t = _MainTex_TexelSize.xy * _InkLineThickness;
                float d0 = LinearDepth(uv + float2(-t.x, -t.y)); float d1 = LinearDepth(uv + float2(0, -t.y)); float d2 = LinearDepth(uv + float2(t.x, -t.y));
                float d3 = LinearDepth(uv + float2(-t.x, 0));   float d4 = LinearDepth(uv + float2(t.x, 0));
                float d5 = LinearDepth(uv + float2(-t.x, t.y)); float d6 = LinearDepth(uv + float2(0, t.y));   float d7 = LinearDepth(uv + float2(t.x, t.y));
                float gx = (d2 + 2 * d4 + d7) - (d0 + 2 * d3 + d5);
                float gy = (d5 + 2 * d6 + d7) - (d0 + 2 * d1 + d2);
                float c = LinearDepth(uv);
                float depthEdge = saturate(length(float2(gx, gy)) / max(0.30, c * 0.05));

            #ifndef INK_DEPTH_ONLY
                float3 nc = SampleSceneNormals(uv);
                float3 n0 = SampleSceneNormals(uv + float2(-t.x, -t.y)); float3 n1 = SampleSceneNormals(uv + float2(t.x, -t.y));
                float3 n2 = SampleSceneNormals(uv + float2(-t.x, t.y));  float3 n3 = SampleSceneNormals(uv + float2(t.x, t.y));
                float normalEdge = saturate((distance(nc, n0) + distance(nc, n1) + distance(nc, n2) + distance(nc, n3)) * 0.25 * 3.0);
            #else
                float normalEdge = 0.0;
            #endif

                return saturate(max(depthEdge, normalEdge));
            }

            // 程序化宣纸：双频颗粒 + 纤维拉丝
            float Paper(float2 uv)
            {
                float2 p = uv * float2(460.0, 820.0);
                float a = frac(sin(dot(floor(p), float2(12.9898, 78.233))) * 43758.5453);
                float b = frac(sin(dot(floor(p * 0.31), float2(39.346, 11.135))) * 24634.6345);
                float fiber = sin((uv.x * 340.0 + uv.y * 36.0) + a * 6.2831) * 0.5 + 0.5;
                return a * 0.5 + b * 0.28 + fiber * 0.22;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float3 scene = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb;
                float lum = dot(scene, float3(0.299, 0.587, 0.114));

                // ⓿ 遮罩：水墨只作用在实体几何上；天空保留本色，不再糊成灰雾
                //    （参考 ChinesePaintingDemo 的 Mask 步骤：先分离"画"与"底"）
                float rawDepth = SampleSceneDepth(i.uv);
                float sky = step(0.55, rawDepth);
                float inkW = 1.0 - sky;

                // ① 提对比 + 提饱和：S 曲线去灰，再拉回色相，画面沉下去而不是蒙灰
                float3 graded = saturate((scene - 0.5) * _InkContrast + 0.5);
                float gLum = dot(graded, float3(0.299, 0.587, 0.114));
                graded = saturate(lerp(gLum.rrr, graded, 1.28f));
                float lum2 = dot(graded, float3(0.299, 0.587, 0.114));

                // ② 墨色浓淡：亮度分阶（硬笔触边界），但保留大半原色，只取墨的骨架
                float steps = max(2.0, _InkWashSteps);
                float q = floor(lum2 * steps) / (steps - 1.0);
                float3 inked = lerp(_InkColor.rgb, _PaperColor.rgb, saturate(q));
                float3 washed = lerp(graded, graded * 0.72 + inked * 0.28, _InkWash);
                float inkMul = lerp(0.30, 1.0, inkW);
                float3 col = lerp(scene, washed, _InkStrength * inkMul);

                // ③ 勾线 + 墨韵：笔锋随时间微微晕开，像墨在宣纸上洇开
                float bleed = sin(i.uv.x * 34.0 + _Time.y * 0.7) * sin(i.uv.y * 27.0 - _Time.y * 0.5) * 0.5 + 0.5;
                float e = Edge(i.uv) * _InkLineStrength * (0.88 + 0.35 * bleed);
                col = lerp(col, _InkColor.rgb, saturate(e) * 0.92 * inkW);

                // ④ 宣纸留白：亮部直接透出纸面（真正的白，不是灰雾）
                float whiteMask = smoothstep(0.74, 0.97, lum2) * _InkWhite * lerp(0.45, 1.0, inkW);
                col = lerp(col, _PaperColor.rgb, whiteMask);

                // ⑤ 纸纹颗粒（轻微，不糊画面）
                float paper = Paper(i.uv);
                col *= 1.0 - (paper - 0.5) * _InkPaper * 0.10 * lerp(0.45, 1.0, inkW);

                // ⑥ 暗部墨韵：让暗处沉下去，产生笔锋
                col = lerp(col, _InkColor.rgb, smoothstep(0.22, 0.0, lum2) * 0.40 * _InkWash * inkW);

                // ⑦ 晕影：收拢视线，去掉“蒙雾”感
                float2 p = i.uv * 2.0 - 1.0;
                float vig = saturate(1.0 - dot(p, p) * _InkVignette * 0.45);
                col *= vig;

                return float4(col, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "InkFXAA"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragFXAA
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);        SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                return o;
            }

            float Lum(float2 uv) { float3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb; return dot(c, float3(0.299, 0.587, 0.114)); }

            // 轻量 FXAA：消除勾线与远山的锯齿，不让水墨变糊
            float4 FragFXAA(Varyings i) : SV_Target
            {
                float2 t = _MainTex_TexelSize.xy;
                float m = Lum(i.uv);
                float nw = Lum(i.uv + float2(-t.x, t.y));
                float ne = Lum(i.uv + float2(t.x, t.y));
                float sw = Lum(i.uv + float2(-t.x, -t.y));
                float se = Lum(i.uv + float2(t.x, -t.y));

                float lMin = min(m, min(min(nw, ne), min(sw, se)));
                float lMax = max(m, max(max(nw, ne), max(sw, se)));
                float lRange = lMax - lMin;
                if (lRange < 0.062) return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);

                float2 dir = float2(-((nw + ne) - (sw + se)), ((nw + sw) - (ne + se)));
                float dirMax = max(abs(dir.x), abs(dir.y));
                float dirReduce = max((nw + ne + sw + se) * 0.25 * 0.125, 1.0 / 128.0);
                float rcpDirMin = 1.0 / (dirReduce * 8.0 + dirMax);
                dir = clamp(dir * rcpDirMin, float2(-8.0, -8.0), float2(8.0, 8.0)) * t;

                float3 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + dir * -0.1667).rgb;
                float3 b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + dir * 0.1667).rgb;
                float3 rg = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb;
                float3 result = (rg * 0.5 + (a + b) * 0.25);
                return float4(result, 1);
            }
            ENDHLSL
        }
    }
}
