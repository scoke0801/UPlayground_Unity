# 차지와 원거리 명중음

게임에는 `Assets/06.Sounds/SFX/Contact`의 단일 채널 WAV만 쓴다. 원본은 `ArtSource/Audio`에서 보존한다. 두 경로 모두 루트 Git의 제외 대상이라 다른 작업 환경에 옮길 때 WAV와 Unity의 .meta를 함께 옮긴다. 대검과 지팡이의 차지 6종, 별 획득, 발사, 명중 2종, 폭발은 44.1kHz PCM을 미리 불러온다.

## 입력 음원

Sound로 만든 여덟 가지 원본은 `ArtSource/Audio/Charge`에 보존한다. `Grip.wav`는 가죽을 쥐는 소리, `Stone.wav`는 돌이 밀리는 소리, `Embers.wav`는 불씨가 튀는 소리, `Inhale.wav`는 공기가 빨려드는 소리다. `Bloom.wav`의 저음을 걷어내고 `Aura.wav`의 부드러운 울림, `Radiance.wav`와 `Stardust.wav`의 흩어지는 입자음을 섞어 지팡이 마법 폭발음을 만든다. 카잔 영상은 차지와 공격 사이의 강약을 참고하는 데만 썼다.

다음 표는 외부에서 가져온 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) 효과음 목록이다. 아래 링크는 배포자의 개별 공개 페이지다. Freesound에서 공개한 고음질 MP3 미리듣기 파일을 `Freesound/<번호>.mp3`로 저장했다.

| 번호 | 제작자 | 효과음 | 사용처 |
|---|---|---|---|
| 534949 | JoeDinesSound | [ARROW_TARGET_IMPACT_SINGLE_ARCHERY_08](https://freesound.org/people/JoeDinesSound/sounds/534949/) | 화살대와 표적의 울림 |
| 384914 | Ali_6868 | [Arrow Impact 1](https://freesound.org/people/Ali_6868/sounds/384914/) | 화살 명중 A |
| 384913 | Ali_6868 | [Arrow Impact 2](https://freesound.org/people/Ali_6868/sounds/384913/) | 화살 명중 B와 표식 |
| 581594 | SamsterBirdies | [Sword draw unsheathe](https://freesound.org/people/SamsterBirdies/sounds/581594/) | 활 표식 완료와 발도 준비 |
| 384915 | Ali_6868 | [Bow Release](https://freesound.org/people/Ali_6868/sounds/384915/) | 활 최대 장력 |
| 500904 | Bertsz | [Spell explosion](https://freesound.org/people/Bertsz/sounds/500904/) | 활 장력과 표식 완료 |
| 817275 | CVLTIV8R | [Magic Spell Impact and Trail Off](https://freesound.org/people/CVLTIV8R/sounds/817275/) | 활 표식과 완료음 |
| 434869 | Nic3_one | [Powerfull Whooshes 2](https://freesound.org/people/Nic3_one/sounds/434869/) | 차지와 마법 발사·폭발의 기류 |

[Kenney의 Impact Sounds 1.0](https://kenney.nl/assets/impact-sounds)에서 `impactBell_heavy_000`, `impactGlass_medium_002`, `impactPunch_heavy_000`, `impactPunch_heavy_003`, `impactWood_heavy_002`를 사용했다. OGG 파일과 배포 조건은 `Kenney/ImpactSounds`에 있다.

## 편집과 재생

저장소 루트에서 `uv run --with numpy --with scipy --with imageio-ffmpeg python Tools/CombatFeedback/mix.py`를 실행하면 기존 근접음까지 다시 생성된다. 차지와 원거리 효과음만 다시 만들 때는 `charge_hits.build`에 출력 폴더와 빈 딕셔너리를 전달한다. `sources.json`에 파일별 사운드 키, 원본 구간, 배속, 지연과 필터, 선택적 페이드인 길이(ms)를 기록한다. 차지 원본의 배속이 음수면 지정한 구간을 뒤집은 뒤 절댓값 배속으로 재생한다. 원본의 강한 부분을 30ms 단위로 측정해 레이어의 상대 음량을 맞추고, 게임 내 볼륨과 거리 감쇠는 SoundEntrySO에서 조절한다.

- 대검은 0.45초, 0.95초, 1.50초에 단계음이 난다. 활과 도는 각 무기의 준비 시점에 짧은 신호를 낸다.
- 대검은 가죽과 돌의 마찰음에 저음이 점차 더해진다. 지팡이는 불씨와 기류 위에 폭발음과 같은 입자음과 울림을 더한다. 1·2단은 역재생으로 별빛이 모이는 느낌을 내고, 3단은 정방향으로 짧은 여운을 남긴다. 두 무기 모두 3단에서 가장 크게 들린다. 지팡이 주입 간격은 일반 0.45초, 빠른 주입 0.2초다.
- 지팡이는 별 획득, 발사, 일반 명중, 폭발에도 금속과 유리, 전자음을 쓰지 않는다. 일반 공격과 차지 공격이 같은 발사음 `Contact_Bolt`를 공유한다. 편집 시 `peak`로 단계별 최대 진폭을 정하고 `room`으로 짧게 퍼지는 잔향을 조절한다.
- 지팡이 폭발은 `Burst`에서 `Contact_MagicBurst`(`MagicBurst.wav`)만 재생한다. 활 궁극기는 `BowBurst`에서 종전의 `Contact_Burst`(`StarBurst.wav`)와 강타 보조음 `Contact_Mark`를 그대로 쓴다.
- 화살과 별 투사체는 각 두 가지 일반 명중음을 교대로 쓴다. 표식 파열과 마법 폭발에는 별도 음원을 쓴다. 네 명중음 모두 8m부터 거리 감쇠를 시작한다.
- 활 표식이 세 개 쌓이면 기존 WeaponResourceStyle 설정에 따라 표적 위치에서 기존 표식 완료음(Contact_Ready)을 35% 크기로 덧붙인다. 표식이 터질 때 나는 소리와 구별된다.
