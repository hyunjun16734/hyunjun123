# Neon Bay — Unity 시작 키트

웹 게임(`neon-bay-3d/`)의 Blender 모델을 유니티로 옮겨 운전해 보는 시작 키트입니다.

- `NeonBayKit/Scripts` — 차 물리 운전(WheelCollider), AI 교통, 낮/밤, 따라가는 카메라, 경광등·사이렌
- `NeonBayKit/Editor/NBSetup.cs` — 메뉴 **Neon Bay → 데모 도시 만들기**: 도로·건물·야자수·차를 자동 배치
- `NeonBayKit/읽어주세요.txt` — 사용법 · 조작
- `tools/` — 게임 모델(.bin/.json + 구운 텍스처)을 FBX로 바꾸는 Blender 스크립트 (만들 때 쓴 것, 참고용)

FBX 모델 156개(약 84MB)는 용량 때문에 저장소에 넣지 않았고, `NeonBayKit/Models/`로 넣은 zip으로 따로 전달했습니다.
유니티 6 (URP) 기준 · 새 Input System / 예전 Input Manager 둘 다 동작.
