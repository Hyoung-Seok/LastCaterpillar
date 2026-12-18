Abandoned Toilet Cabin (Low Poly) — Unity FBX conversion
=====================================================

원본: Abandoned Toilet Cabin (Low Poly)
제작자: Berk Gedik (https://sketchfab.com/berkgedik)
출처: https://sketchfab.com/3d-models/abandoned-toilet-cabin-low-poly-8083b3d2134f4e98a34d891fa7915dcc
라이선스: CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/)
변경 사항: GLB에서 FBX로 포맷 변환, 불필요한 빈 노드 정리, 루트 피벗 바닥 중앙으로 이동, 텍스처 PNG 추출 및 Unity MaskMap 채널 변환. 메시와 UV 원본 유지.

[구성]
- Abandoned_Toilet_Cabin.fbx: 5개의 자식 메시, 5개 머티리얼
- Textures/: 각 머티리얼별 2048×2048 PNG 4종 (총 20개)
  * _BaseColor.png : 원본 알베도
  * _Normal.png    : 원본 노멀
  * _ORM.png       : 원본 glTF 맵 (R=AO, G=Roughness, B=Metallic)
  * _UnityMask.png : R=Metallic, G=AO, B=255, A=Smoothness(1-Roughness)
- 원본 전체 크기 유지: 가로 1.178m, 깊이 1.163m, 높이 2.000m(Blender 기준).
- 루트의 바닥 중앙을 월드 원점에 맞춤. FBX 재임포트 시 3,898 tris, 5 meshes, UV 일치 확인.

[Unity 사용 방법 — URP Lit / Standard Metallic]
1. ZIP 압축 해제 후 Abandoned_Toilet_Cabin 폴더 전체를 Assets 하위로 복사.
2. FBX Materials 탭에서 필요한 경우 Extract Materials 또는 기존 머티리얼을 연결.
3. 머티리얼 이름( Door, Door_Hang, Toilet_Blue, Toilet_Hang, Toilet_Top )과
   같은 이름의 텍스처를 연결.
   Base Map / Albedo: _BaseColor (sRGB 켜기)
   Normal Map: _Normal (Texture Type: Normal map)
   Metallic Map: _UnityMask (sRGB 끄기)
   Occlusion Map: 동일한 _UnityMask (G 채널)
   Smoothness Source: Metallic Alpha, Smoothness: 1
4. 원본 glTF는 Double-sided 재질을 사용함. 필요한 경우 URP Lit의 Render Face를 Both로 설정.
5. HDRP Lit의 경우 동일한 _UnityMask를 Mask Map 슬롯에 사용할 수 있음.

FBX 자체는 기본 색상 및 노멀의 상대 경로를 참조합니다.
Roughness/Metallic/AO는 FBX-PBR 호환 한계 때문에 Unity에서 직접 연결하는 것을 권장합니다.
Unity 실행 환경에서 실제 재임포트는 검증하지 않았습니다.

[Credit Example]
"Abandoned Toilet Cabin (Low Poly)" by Berk Gedik
https://sketchfab.com/3d-models/abandoned-toilet-cabin-low-poly-8083b3d2134f4e98a34d891fa7915dcc
Licensed under CC BY 4.0: https://creativecommons.org/licenses/by/4.0/
Changes: Converted to FBX, reorganized hierarchy and ground pivot, extracted and repacked textures.
