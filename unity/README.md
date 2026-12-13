# Neon Bay — Unity 시작 키트

웹 게임(`neon-bay-3d/`)의 Blender 모델을 유니티로 옮겨 운전해 보는 시작 키트입니다.

- `NeonBayKit/Scripts` — 걷기(F로 타고 내리기), 차·전차 물리 운전(WheelCollider), 헬기·전투기·배 조종, 포탑·발사·폭발, AI 교통 + 신호등, 관람차·롤러코스터, 낮/밤, 따라가는 카메라, 경광등·사이렌
- `NeonBayKit/Editor/NBSetup.cs` — 메뉴 **Neon Bay → 도시 만들기**: 시내 20블록·공항·군부대·명소 공원·놀이공원·바다·주택가에 모델 156개와 탈것 40여 대를 자동 배치
- `map_layout.png` — 자동 배치 위에서 본 배치도 (겹침 확인용)
- `NeonBayKit/읽어주세요.txt` — 사용법 · 조작
- `tools/` — 게임 모델(.bin/.json + 구운 텍스처)을 FBX로 바꾸는 Blender 스크립트 (만들 때 쓴 것, 참고용)

FBX 모델 156개(약 84MB)는 용량 때문에 저장소에 넣지 않았고, `NeonBayKit/Models/`로 넣은 zip으로 따로 전달했습니다.
유니티 6 (URP) 기준 · 새 Input System / 예전 Input Manager 둘 다 동작.
