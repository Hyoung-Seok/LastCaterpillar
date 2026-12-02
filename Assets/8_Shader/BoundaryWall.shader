Shader "Custom/BoundaryWall"
{
    // 플레이 영역 경계 차단벽 (격리 봉쇄선 홀로그램).
    // 메시: 유니티 기본 Quad, 오브젝트 forward(+Z) = 맵 바깥 방향 (CityGenerator.CreateWall 규약).
    // 무늬 좌표 = UV × 오브젝트 스케일 = "미터" → 벽 길이가 달라도 줄무늬 간격 일정(타일링 불필요).
    //
    // 기울기: 버텍스 셰이더에서 높이만큼 바깥(+forward)으로 밀어 눕힘 (_Tilt, 양수=위가 바깥으로).
    //   트랜스폼 회전은 CreateWall이 매번 덮어쓰므로 셰이더에서 처리. 콜라이더는 수직 그대로
    //   → 바닥선(=경계)은 변하지 않음. 렌더 bounds는 수직 기준이라 화면 가장자리에서 컬링이
    //   살짝 일찍 될 수 있음(기울기 크면 확인).
    // 표시 높이: _HeightMin~_HeightMax(m) 밖은 투명. 오브젝트 높이(wallYScale)보다 크면 잘림.
    //
    // 근접 페이드: 전역 _BoundaryFadeCenter(xyz = 플레이어 월드 위치)에서 가까운 부분만 드러남.
    //   값은 BoundaryFadeSource 컴포넌트가 매 프레임 Shader.SetGlobalVector로 넣음.
    //   어두운 도시에서 벽이 상시 발광하면 분위기를 깨므로, 멀리서는 바닥 띠만 희미하게 보임.
    Properties
    {
        [Header(Color)]
        [HDR] _StripeColor ("Stripe Color", Color)        = (2.0, 0.35, 0.08, 1)
        [HDR] _BaseColor   ("Base Color", Color)          = (1.0, 0.15, 0.05, 1)
        _BaseAlpha         ("Base Alpha", Range(0, 1))    = 0.12

        [Header(Warning Stripes)]
        _StripeWidth       ("Stripe Period (m)", Range(0.2, 10)) = 2.0
        _StripeDuty        ("Stripe Fill (0~1)", Range(0.05, 0.95)) = 0.45
        _StripeAlpha       ("Stripe Alpha", Range(0, 1))  = 0.45
        _StripeSpeed       ("Stripe Scroll (m/s)", Range(-5, 5)) = 0.6

        [Header(Scanlines)]
        _ScanPeriod        ("Scanline Period (m)", Range(0.05, 2)) = 0.25
        _ScanStrength      ("Scanline Strength", Range(0, 1)) = 0.35
        _ScanSpeed         ("Scanline Speed (m/s)", Range(-5, 5)) = 0.8

        [Header(Shape)]
        _Tilt              ("Tilt (deg, + = lean outward)", Range(-60, 60)) = 25
        _HeightMin         ("Visible Height Min (m)", Range(0, 50)) = 0
        _HeightMax         ("Visible Height Max (m)", Range(0.1, 50)) = 4
        _HeightSoft        ("Height Edge Softness (m)", Range(0.001, 2)) = 0.15

        [Header(Top Edge Line)]
        [HDR] _EdgeColor   ("Edge Line Color", Color) = (3.0, 0.6, 0.15, 1)
        _EdgeWidth         ("Edge Line Width (m)", Range(0, 0.5)) = 0.06
        _EdgeAlpha         ("Edge Line Alpha", Range(0, 1)) = 0.9

        [Header(Ground Band)]
        _BandHeight        ("Ground Band Height (m)", Range(0.05, 5)) = 0.6
        _BandAlpha         ("Ground Band Alpha", Range(0, 1)) = 0.9
        _TopFadeHeight     ("Fade To Top (0~1 of visible range)", Range(0.01, 1)) = 0.8

        [Header(Proximity Fade)]
        _FadeNear          ("Fully Visible Within (m)", Range(0, 100)) = 12
        _FadeFar           ("Hidden Beyond (m)", Range(0, 150)) = 30
        _FarBandAlpha      ("Far Ground Band Alpha", Range(0, 1)) = 0.15

        [Header(Flicker)]
        _FlickerStrength   ("Flicker Strength", Range(0, 1)) = 0.1
        _FlickerSpeed      ("Flicker Speed", Range(0, 30)) = 12
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off    // 카메라 쪽 벽(아래쪽 벽)은 뒷면이 보이므로 양면 렌더

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posWS       : TEXCOORD0; // 기울인 뒤 월드 위치 (근접 페이드용)
                float2 wallM       : TEXCOORD1; // x=벽 따라 m, y=바닥에서 높이 m (기울기와 무관한 벽 면 좌표)
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _StripeColor;
                float4 _BaseColor;
                float  _BaseAlpha;
                float  _StripeWidth;
                float  _StripeDuty;
                float  _StripeAlpha;
                float  _StripeSpeed;
                float  _ScanPeriod;
                float  _ScanStrength;
                float  _ScanSpeed;
                float  _Tilt;
                float  _HeightMin;
                float  _HeightMax;
                float  _HeightSoft;
                float4 _EdgeColor;
                float  _EdgeWidth;
                float  _EdgeAlpha;
                float  _BandHeight;
                float  _BandAlpha;
                float  _TopFadeHeight;
                float  _FadeNear;
                float  _FadeFar;
                float  _FarBandAlpha;
                float  _FlickerStrength;
                float  _FlickerSpeed;
            CBUFFER_END

            // 전역 값: 머티리얼마다가 아니라 스크립트가 한 번에 넣으므로 CBUFFER 밖에 선언
            float4 _BoundaryFadeCenter;

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                // 오브젝트 축의 월드 길이 = 스케일 (x=벽 길이, y=벽 높이)
                float3 axisX = float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20);
                float3 axisY = float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21);
                float3 axisZ = float3(UNITY_MATRIX_M._m02, UNITY_MATRIX_M._m12, UNITY_MATRIX_M._m22);
                float  height = IN.uv.y * length(axisY);          // 바닥에서 높이(m)

                // 눕히기: 높이 h인 점을 바깥으로 h·tan(θ)만큼 밀고, 높이는 h·cos 비율로 낮춤
                //  → 벽 면 위의 길이(h)는 그대로, 경사면이 됨 (바닥선 h=0은 고정)
                float  rad     = radians(_Tilt);
                float3 outward = normalize(axisZ);
                float3 posWS   = TransformObjectToWorld(IN.positionOS.xyz);
                posWS += outward * (height * sin(rad));
                posWS.y -= height * (1.0 - cos(rad));

                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.posWS = posWS;
                OUT.wallM = float2(IN.uv.x * length(axisX), height);
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                float along  = IN.wallM.x;                 // 벽을 따라가는 거리(m)
                float h      = IN.wallM.y;                 // 벽 면을 따라 바닥에서 거리(m)

                // ----- 0) 표시 높이 범위 -----
                float range  = max(_HeightMax - _HeightMin, 1e-3);
                float height = h - _HeightMin;             // 표시 범위 바닥 기준 높이
                float t      = height / range;             // 0=범위 바닥, 1=범위 꼭대기
                float aaH    = max(fwidth(h), 1e-5);
                float inRange = smoothstep(_HeightMin - aaH, _HeightMin + aaH, h)
                              * (1.0 - smoothstep(_HeightMax - _HeightSoft, _HeightMax, h));

                // ----- 1) 사선 경고 줄무늬 (45°, 위로 스크롤) -----
                float s     = (along + height) / _StripeWidth - _Time.y * _StripeSpeed / _StripeWidth;
                float sf    = frac(s);
                float aaS   = max(fwidth(s), 1e-5);        // 픽셀 1개 폭 → 계단 방지
                float stripe = smoothstep(_StripeDuty - aaS, _StripeDuty + aaS, sf)
                             * (1.0 - smoothstep(1.0 - aaS, 1.0, sf));

                // ----- 2) 가로 스캔라인 (위로 흐름) -----
                float scan = frac(height / _ScanPeriod - _Time.y * _ScanSpeed / _ScanPeriod);
                scan = 1.0 - _ScanStrength * smoothstep(0.0, 0.5, abs(scan - 0.5) * 2.0 - 0.5);

                // ----- 3) 바닥 띠 + 위로 갈수록 옅어짐 -----
                float band    = 1.0 - smoothstep(0.0, _BandHeight, height);
                float topFade = 1.0 - smoothstep(0.0, _TopFadeHeight, t);

                // 꼭대기 테두리 선: 경사면의 끝을 선으로 잡아줘서 "판" 두께감
                // (위쪽 소프트 페이드 구간 바로 아래에 두어 페이드에 먹히지 않게)
                float edgeD  = abs(h - (_HeightMax - _HeightSoft - _EdgeWidth));
                float edge   = 1.0 - smoothstep(_EdgeWidth - aaH, _EdgeWidth + aaH, edgeD);

                // ----- 4) 근접 페이드 (수평 거리) -----
                float d    = distance(IN.posWS.xz, _BoundaryFadeCenter.xz);
                float near = 1.0 - smoothstep(_FadeNear, max(_FadeFar, _FadeNear + 0.01), d);

                // ----- 5) 홀로그램 깜빡임 (아주 약하게) -----
                float flicker = 1.0 - _FlickerStrength * (0.5 + 0.5 * sin(_Time.y * _FlickerSpeed + sin(_Time.y * 3.7) * 2.0));

                // 합성: 바탕 + 줄무늬 (근접에서만), 바닥 띠는 멀리서도 희미하게 남김
                float bodyA  = (_BaseAlpha + stripe * _StripeAlpha) * topFade * scan * near;
                float bandA  = band * _BandAlpha * max(near, _FarBandAlpha / max(_BandAlpha, 1e-4));
                float edgeA  = edge * _EdgeAlpha * near;
                float alpha  = saturate(max(max(bodyA, bandA), edgeA)) * inRange * flicker;

                half3 col = lerp(_BaseColor.rgb, _StripeColor.rgb, saturate(stripe + band));
                col = lerp(col, _EdgeColor.rgb, edge);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
