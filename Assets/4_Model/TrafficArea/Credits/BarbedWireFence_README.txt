Barbed Wire Fence — Unity용 FBX 변환

[구성]
Barbed_Wire_Fence.fbx
Textures/ : 1024 x 1024 PNG 텍스처 14장
3개 메시/재질: Metal (금속 기둥), ChainLink (철망), BarbedWire (가시철선)
200 triangles / 324 vertices (Blender 기준).
원본 크기 약 1.544m(폭) × 2.000m(높이) × 0.211m(깊이).
바닥 중앙 피벗, 원본 기하와 UV 유지.

[Unity 적용 — URP Lit 기준]
1. 폴더 전체를 프로젝트 Assets 안에 복사한다.
2. FBX의 재질 3개에 대응하는 URP/Lit 재질을 만들고 연결한다.
   Metal, ChainLink, BarbedWire 각각:
   - Base Map: <재질명>_BaseColor.png (sRGB On, Color=흰색).
   - Normal Map: <재질명>_Normal.png (Texture Type=Normal map).
   - Metallic Map: <재질명>_UnityMask.png (sRGB Off, Alpha Source=Input Texture Alpha).
   - Occlusion Map: 같은 UnityMask (G 채널 AO).
   - Smoothness Source: Metallic Alpha. Smoothness 배율=1.
3. Metal은 Surface Type=Opaque, Alpha Clipping=Off.
   ChainLink과 BarbedWire는 투명 알파를 써야 철망과 철선 사이가 뚫린다.
   게임용 권장 설정: Surface Type=Opaque, Alpha Clipping=On,
   Render Face=Both. Threshold는 0.25부터 테스트해 조정.
   이 두 BaseColor 이미지에서 Alpha Source=Input Texture Alpha,
   Alpha Is Transparency=On을 권장. 먼 거리에서 철선이 사라지면
   Mip Maps Preserve Coverage와 Alpha Cutoff Value를 조정한다.
   원본 GLB와 같은 부드러운 알파 혼합을 원하면 Transparent,
   Alpha Blending 및 Render Face Both를 사용할 수 있다.
4. FBX 가져오기에서 재질을 생성/추출할 수 있지만, 투명 및 PBR 연결은
   Unity에 따라 수동 설정이 필요하다. Unity에서 직접 검증하지 않았으며
   Blender FBX 재임포트에서 메시, UV, 스케일, BaseColor·Normal 경로를 검증했다.

[텍스처 메모]
_BaseColor: 원본 glTF baseColorFactor(있는 경우)를 sRGB/선형 변환을 고려해
RGB에 반영한 색상. 원래의 알파 채널을 그대로 보존했다.
_OriginalBaseColor: Metal과 ChainLink의 색상 배율 적용 전 원본.
_Normal: 원본 노멀 텍스처.
_ORM: 원본 Occlusion(R), Roughness(G), Metallic(B).
_UnityMask: Metallic(R), AO(G), Detail Mask(B=255), Smoothness(A).
Smoothness = 1 - 원본 Roughness × glTF roughnessFactor.
원본 Emission 맵 3장은 완전히 검은색이어서 생략(Emission Off).
HDRP/Lit에서는 UnityMask를 Mask Map에 연결할 수 있다.
Built-in Standard에서는 Metallic/Occlusion용으로 동일한 UnityMask를 사용하고
철망·가시철선은 Cutout을 사용한다. 양면 렌더링은 별도 셰이더가 필요할 수 있다.

[원본 및 크레딧]
Title: Barbed Wire Fence
Author: John Doe (https://sketchfab.com/JohnDoe2311)
Source: https://sketchfab.com/3d-models/barbed-wire-fence-f1c1c8e8052a41b7aa10e4a60fa0bcb9
License: Creative Commons Attribution 4.0 International
https://creativecommons.org/licenses/by/4.0/
변경: GLB를 FBX로 변환, 바닥 중앙 피벗 조정, 텍스처 추출 및 Unity용 색상/마스크 변환.
크레딧 표기 예시:
"Barbed Wire Fence" by John Doe, CC BY 4.0, adapted (FBX conversion,
pivot adjustment and texture repacking). Source and license links above.
