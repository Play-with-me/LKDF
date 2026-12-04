Shader "CuuChau/LobbyLivingPainting"
{
    Properties
    {
        [PerRendererData] _MainTex ("Backdrop Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)

        [NoScaleOffset] _FlowMaskTex ("Flow Mask (R:WF G:Riv B:Mist)", 2D) = "black" {}
        [NoScaleOffset] _ExtraMaskTex ("Extra Mask (R:Pine G:Sky B:Tilt)", 2D) = "black" {}
        _BackdropUvRect ("Backdrop Atlas UV Rect (minU,minV,wU,hV)", Vector) = (0, 0, 1, 1)

        _SkyAmount ("Sky Cloud Flow", Range(0, 1.5)) = 1.05
        _BirdsAmount ("Distant Birds", Range(0, 1.5)) = 1.00
        _MistAmount ("Valley Mist", Range(0, 1.5)) = 1.10
        _WaterfallAmount ("Waterfall & Stream", Range(0, 1.5)) = 1.00
        _RiverAmount ("River Current", Range(0, 1.5)) = 1.00
        _PineAmount ("Pine Wind Sway", Range(0, 1.5)) = 0.85
        _LanternAmount ("Lantern Flicker", Range(0, 1.5)) = 1.00
        [Toggle] _ReducedMotion ("Reduced Motion", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local __ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local __ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                float4 mask          : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            sampler2D _FlowMaskTex;
            sampler2D _ExtraMaskTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;
            int _UIVertexColorAlwaysGammaSpace;
            float4 _BackdropUvRect;

            float _SkyAmount;
            float _BirdsAmount;
            float _MistAmount;
            float _WaterfallAmount;
            float _RiverAmount;
            float _PineAmount;
            float _LanternAmount;
            float _ReducedMotion;
            float _GlobalReducedMotion;

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * valueNoise(p);
                    p = p * 2.04 + float2(13.1, 7.7);
                    a *= 0.5;
                }
                return v;
            }

            float3 SamplePaintSrgb(float2 topUv)
            {
                float2 paintUv = float2(saturate(topUv.x), 1.0 - saturate(topUv.y));
                float2 atlasUv = _BackdropUvRect.xy + paintUv * _BackdropUvRect.zw;
                half3 c = tex2Dlod(_MainTex, float4(atlasUv, 0.0, 0.0)).rgb;
                return IsGammaSpace() ? (float3)c : LinearToGammaSpace(c);
            }

            float4 SampleMaskRaw(sampler2D maskTex, float2 topUv)
            {
                float2 paintUv = float2(saturate(topUv.x), 1.0 - saturate(topUv.y));
                return tex2Dlod(maskTex, float4(paintUv, 0.0, 0.0));
            }

            float3 SampleSafeAdvect(float2 topUv, float2 dir, float speed, float amp, float timeSec, bool isSkyChannel)
            {
                float cycle = timeSec * speed;
                float p0 = frac(cycle);
                float p1 = frac(cycle + 0.5);
                float w = abs(2.0 * p0 - 1.0);
                float2 uv0 = clamp(topUv - dir * (p0 - 0.5) * amp, 0.002, 0.998);
                float2 uv1 = clamp(topUv - dir * (p1 - 0.5) * amp, 0.002, 0.998);

                float ok0 = isSkyChannel
                    ? smoothstep(0.68, 0.96, SampleMaskRaw(_ExtraMaskTex, uv0).g)
                    : smoothstep(0.32, 0.72, SampleMaskRaw(_FlowMaskTex, uv0).b);
                float ok1 = isSkyChannel
                    ? smoothstep(0.68, 0.96, SampleMaskRaw(_ExtraMaskTex, uv1).g)
                    : smoothstep(0.32, 0.72, SampleMaskRaw(_FlowMaskTex, uv1).b);

                float3 baseCol = SamplePaintSrgb(topUv);
                float3 c0 = lerp(baseCol, SamplePaintSrgb(uv0), ok0);
                float3 c1 = lerp(baseCol, SamplePaintSrgb(uv1), ok1);
                return lerp(c0, c1, w);
            }

            float BirdAlpha(float2 topUv, float2 pos, float scale, float speedPhase, float seed, float timeSec)
            {
                float2 rel = (topUv - pos) * float2(1.7778, 1.0);
                if (abs(rel.x) > scale * 1.45 || abs(rel.y) > scale * 1.15) return 0.0;
                float2 q = rel / scale;

                float glideWin = smoothstep(-0.35, 0.35, sin(timeSec * 0.72 + seed * 4.3));
                float wingOsc = sin(timeSec * (4.4 + speedPhase) + seed * 6.283);
                float flap = wingOsc * lerp(0.14, 1.0, glideWin);

                float ax = abs(q.x);
                float wingY = -0.18 * sin(min(ax, 1.15) * 2.5) + flap * (-0.34 * ax + 0.16 * ax * ax);
                float dy = q.y - wingY;
                float thick = lerp(0.088, 0.014, smoothstep(0.0, 1.12, ax));
                float wingMask = (1.0 - smoothstep(thick * 0.65, thick * 1.45, abs(dy)))
                               * (1.0 - smoothstep(0.95, 1.16, ax));
                float bodyMask = 1.0 - smoothstep(0.06, 0.125, length(float2(q.x * 0.65, q.y * 1.35)));
                return saturate(max(wingMask, bodyMask));
            }

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float4 vPosition = UnityObjectToClipPos(v.vertex);
                OUT.worldPosition = v.vertex;
                OUT.vertex = vPosition;

                float2 pixelSize = vPosition.w;
                pixelSize /= abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));

                float4 clampedRect = clamp(_ClipRect, -2e10, 2e10);
                OUT.texcoord = v.texcoord;
                OUT.mask = float4(
                    v.vertex.xy * 2.0 - clampedRect.xy - clampedRect.zw,
                    0.25 / (0.25 * float2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixelSize.xy))
                );

                if (_UIVertexColorAlwaysGammaSpace && !IsGammaSpace())
                {
                    v.color.rgb = UIGammaToLinear(v.color.rgb);
                }

                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 atlasSize = max(_BackdropUvRect.zw, float2(0.0001, 0.0001));
                float2 paintUv = saturate((IN.texcoord.xy - _BackdropUvRect.xy) / atlasSize);
                float2 topUv = float2(paintUv.x, 1.0 - paintUv.y);

                float motionScale = 1.0 - saturate(max(_ReducedMotion, _GlobalReducedMotion));
                float t = _Time.y * motionScale;

                half4 baseSample = tex2Dlod(_MainTex, float4(IN.texcoord.xy, 0.0, 0.0)) + _TextureSampleAdd;
                float4 m = tex2Dlod(_FlowMaskTex, float4(paintUv, 0.0, 0.0));
                float4 ex = tex2Dlod(_ExtraMaskTex, float4(paintUv, 0.0, 0.0));

                float mWaterfall = smoothstep(0.04, 0.42, m.r);
                float mRiver = smoothstep(0.06, 0.55, m.g);
                float mMist = smoothstep(0.03, 0.38, m.b);
                float mPine = smoothstep(0.05, 0.48, ex.r);
                float mSky = smoothstep(0.06, 0.52, ex.g);
                float wfTilt = ex.b;

                float3 baseSrgb = IsGammaSpace() ? (float3)baseSample.rgb : LinearToGammaSpace(baseSample.rgb);
                float3 finalSrgb = baseSrgb;

                if (motionScale > 0.01)
                {
                    // 1. Pine canopies gentle wind sway
                    if (mPine > 0.01 && _PineAmount > 0.001)
                    {
                        float swayX = (sin(t * 1.25 + topUv.x * 5.2 + topUv.y * 4.1) * 0.7
                                     + sin(t * 2.15 + topUv.x * 8.4) * 0.3) * 0.0024;
                        float swayY = cos(t * 1.05 + topUv.x * 6.0) * 0.0010;
                        float2 pineUv = topUv + float2(swayX, swayY) * mPine * _PineAmount;
                        float3 pineCol = SamplePaintSrgb(pineUv);
                        finalSrgb = lerp(finalSrgb, pineCol, mPine);
                    }

                    // 2. Sky Clouds gliding independently behind stationary rock spires
                    if (mSky > 0.01 && _SkyAmount > 0.001)
                    {
                        float skyCore = mSky * mSky;
                        float skySpeed = 0.095 * (0.65 + 0.35 * _SkyAmount);
                        float3 advSky = SampleSafeAdvect(topUv, float2(1.0, -0.05), skySpeed, 0.022 * skyCore * _SkyAmount, t, true);

                        float c1 = fbm(topUv * float2(3.6, 8.6) - float2(t * 0.090 * _SkyAmount, t * 0.007));
                        float c2 = fbm(topUv * float2(7.8, 17.5) - float2(t * 0.155 * _SkyAmount, -t * 0.005));
                        float cloudWave = (c1 * 0.62 + c2 * 0.38 - 0.48) * 0.30 * _SkyAmount;
                        float3 skyCol = advSky * (1.0 + cloudWave) + float3(0.032, 0.020, 0.006) * max(0.0, cloudWave) * 2.2;
                        finalSrgb = lerp(finalSrgb, skyCol, mSky * 0.96);
                    }

                    // 3. Distant Ink Birds gliding across sunset sky (occluded by mountain silhouettes)
                    if (mSky > 0.14 && _BirdsAmount > 0.001)
                    {
                        float birdOcc = smoothstep(0.22, 0.68, mSky);
                        float flockSum = 0.0;

                        for (int i = 0; i < 3; i++)
                        {
                            float fi = (float)i;
                            float prog = frac(0.28 + t * 0.036 - fi * 0.052);
                            float bx = lerp(0.14, 0.87, prog);
                            float by = 0.225 + fi * 0.022 + sin(t * 0.35 + fi * 1.4) * 0.011 - prog * 0.030;
                            float sc = lerp(0.0098, 0.0074, fi * 0.45);
                            flockSum = max(flockSum, BirdAlpha(topUv, float2(bx, by), sc, fi * 0.35, 0.2 + fi * 0.41, t));
                        }

                        for (int j = 0; j < 2; j++)
                        {
                            float fj = (float)j;
                            float prog2 = frac(0.22 + t * 0.028 + fj * 0.045);
                            float bx2 = lerp(0.84, 0.16, prog2);
                            float by2 = 0.205 + fj * 0.018 + cos(t * 0.32 + fj * 2.0) * 0.008;
                            flockSum = max(flockSum, BirdAlpha(topUv, float2(bx2, by2), 0.0072 - fj * 0.0010, fj * 0.5, 1.3 + fj * 0.67, t));
                        }

                        float3 birdInk = lerp(float3(0.20, 0.14, 0.09), finalSrgb, 0.32);
                        finalSrgb = lerp(finalSrgb, birdInk, flockSum * birdOcc * 0.85 * clamp(_BirdsAmount, 0.0, 1.5));
                    }

                    // 4. Rolling Valley & Waterfall-Base Mist
                    if (mMist > 0.01 && _MistAmount > 0.001)
                    {
                        float mistCore = mMist * mMist;
                        float mistSpeed = 0.11 * (0.65 + 0.35 * _MistAmount);
                        float3 advMist = SampleSafeAdvect(topUv, float2(0.92, -0.22), mistSpeed, 0.018 * mistCore * _MistAmount, t, false);

                        float wLarge = fbm(topUv * float2(3.8, 7.6) - float2(t * 0.14 * _MistAmount, t * 0.028 * _MistAmount));
                        float wSwirl = fbm(topUv * float2(8.4, 15.0) - float2(t * 0.21 * _MistAmount, -t * 0.018 * _MistAmount));
                        float mistWave = (wLarge * 0.62 + wSwirl * 0.38 - 0.46) * 0.42 * _MistAmount;

                        float2 dPoolL = (topUv - float2(0.275, 0.79)) * float2(8.0, 14.0);
                        float2 dPoolR = (topUv - float2(0.745, 0.72)) * float2(8.0, 14.0);
                        float poolL = exp(-dot(dPoolL, dPoolL));
                        float poolR = exp(-dot(dPoolR, dPoolR));
                        float spray = (fbm(topUv * float2(14.0, 18.0) - float2(0.0, t * 0.35 * _MistAmount)) - 0.45) * 0.32 * (poolL + poolR);

                        float3 mistTone = advMist * (1.0 + mistWave + spray) + float3(0.045, 0.042, 0.036) * max(0.0, mistWave + spray);
                        finalSrgb = lerp(finalSrgb, mistTone, saturate(mMist * 1.05));
                    }

                    // 5. Connected River Downstream Current (0 shoreline & boat jitter)
                    if (mRiver > 0.01 && _RiverAmount > 0.001)
                    {
                        float rivFlow = fbm(float2(topUv.x * 24.0, topUv.y * 42.0 - t * 1.15 * _RiverAmount));
                        float rivCrest = sin(topUv.y * 145.0 - t * 2.25 * _RiverAmount + rivFlow * 4.2);
                        float2 innerUv = topUv + float2(rivCrest * 0.0005, (rivFlow - 0.5) * 0.0006) * (mRiver * mRiver) * _RiverAmount;
                        float3 rivCol = SamplePaintSrgb(innerUv);
                        float sheen = 1.0 + ((rivCrest * 0.5 + 0.5) * 0.52 + (rivFlow - 0.46) * 0.78) * 0.16 * _RiverAmount;
                        finalSrgb = lerp(finalSrgb, rivCol * sheen, mRiver);
                    }

                    // 6. Rock-Steady Seamless Waterfall & Feeder Streams
                    if (mWaterfall > 0.01 && _WaterfallAmount > 0.001)
                    {
                        float tiltAng = (wfTilt - 0.5) * 1.25;
                        float ca = cos(tiltAng);
                        float sa = sin(tiltAng);
                        float2 streamUv = float2(topUv.x * ca - topUv.y * sa, topUv.x * sa + topUv.y * ca);

                        float nFast = fbm(float2(streamUv.x * 125.0, streamUv.y * 13.5 - t * 2.95 * _WaterfallAmount));
                        float nSurge = fbm(float2(streamUv.x * 62.0 + 5.7, streamUv.y * 7.5 - t * 1.75 * _WaterfallAmount));
                        float waterGrain = nFast * 0.56 + nSurge * 0.44;

                        float coreWeight = mWaterfall * mWaterfall;
                        float2 coreUv = topUv + float2((waterGrain - 0.5) * 0.0012, -waterGrain * 0.0008) * coreWeight * _WaterfallAmount;
                        float3 wfSample = SamplePaintSrgb(coreUv);

                        float origLum = dot(wfSample, float3(0.299, 0.587, 0.114));
                        float highlightGate = smoothstep(0.24, 0.70, origLum);
                        float foamDelta = (waterGrain - 0.45) * 0.76 * highlightGate * _WaterfallAmount;
                        float3 wfFinal = wfSample * (1.0 + foamDelta);
                        finalSrgb = lerp(finalSrgb, wfFinal, mWaterfall);
                    }

                    // 7. Natural Lantern Candle Breathing
                    if (_LanternAmount > 0.001)
                    {
                        float dL = length((topUv - float2(0.0975, 0.405)) * float2(1.0, 0.40));
                        float dR = length((topUv - float2(0.9025, 0.408)) * float2(1.0, 0.40));
                        float prox = max(smoothstep(0.11, 0.012, dL), smoothstep(0.11, 0.012, dR));
                        float warmth = smoothstep(0.14, 0.40, finalSrgb.r - finalSrgb.b);
                        float lum = dot(finalSrgb, float3(0.299, 0.587, 0.114));
                        float pulseL = sin(t * 2.7) * 0.55 + sin(t * 6.5) * 0.30 + sin(t * 11.1) * 0.15;
                        float pulseR = sin(t * 2.5 + 1.9) * 0.55 + sin(t * 7.0 + 1.1) * 0.30 + sin(t * 10.6) * 0.15;
                        float pulse = (topUv.x < 0.5) ? pulseL : pulseR;
                        float boost = 1.0 + prox * warmth * smoothstep(0.16, 0.62, lum) * pulse * 0.14 * _LanternAmount;
                        finalSrgb *= float3(boost, lerp(1.0, boost, 0.84), lerp(1.0, boost, 0.42));
                    }
                }

                finalSrgb = saturate(finalSrgb);
                half3 outRgb = IsGammaSpace() ? (half3)finalSrgb : GammaToLinearSpace(finalSrgb);
                half4 color = half4(outRgb, baseSample.a) * IN.color;

                #ifdef UNITY_UI_CLIP_RECT
                half2 mclip = saturate((_ClipRect.zw - _ClipRect.xy - abs(IN.mask.xy)) * IN.mask.zw);
                color.a *= mclip.x * mclip.y;
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }
}
