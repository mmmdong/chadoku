# UIFramework

Unity용 Passive View MVP UI 프레임워크입니다.

- VContainer가 Presenter를 생성합니다.
- View는 입력을 R3 스트림으로 내보냅니다.
- UniTask 기반 Navigator가 화면 스택과 모달 팝업 스택을 관리하고, 팝업 결과를 `await`로 돌려줍니다.
- `ReactiveList<T>`를 GPM InfiniteScroll에 연결합니다.
- StatefulUI의 `StatefulComponent`로 View를 구현할 수 있도록 Role 기반 확장 메서드를 제공합니다.

- **버전:** 0.3.0
- **Unity:** 6000.3.29f1

## 패키지 구성

`UIFramework_<버전>.unitypackage`(예: `UIFramework_0.3.0.unitypackage`) 하나에 프레임워크와 필요한 서드파티 플러그인이 모두 들어 있습니다.

| 경로 | 내용 |
|---|---|
| `Assets/UIFramework/` | UIFramework 본체 (Runtime, InfiniteScroll, StatefulUI 어댑터, Samples, 이 문서) |
| `Assets/Plugins/UniTask/` | UniTask |
| `Assets/Plugins/R3.Unity/` | R3 Unity 확장 (`R3.Unity`) |
| `Assets/Plugins/VContainer/` | VContainer |
| `Assets/Plugins/MCPForUnity/` | MCP for Unity (AI 도구와 Unity 에디터를 잇는 에디터 도구) |
| `Assets/Plugins/UIParticle/` | UI Particle (uGUI에서 파티클 렌더링) |
| `Assets/Plugins/StatefulUI/` | StatefulUI (상태 기반 UI 구성) |
| `Assets/Packages/` | R3 코어 DLL과 의존 DLL (NuGet 패키지에서 가져옴) |
| `Assets/GPM/` | NHN GPM Common, CacheStorage, UI |

### 동봉 플러그인

| 플러그인 | 버전 | 위치 | 라이선스 | 출처 |
|---|---|---|---|---|
| `com.cysharp.unitask` | 2.5.11 | `Assets/Plugins/UniTask` | MIT | https://github.com/Cysharp/UniTask |
| `com.cysharp.r3` (R3.Unity) | 1.3.1 | `Assets/Plugins/R3.Unity` | MIT | https://github.com/Cysharp/R3 |
| `R3` (NuGet) | 1.3.1 | `Assets/Packages/R3.1.3.1` | MIT | https://www.nuget.org/packages/R3 |
| `Microsoft.Bcl.AsyncInterfaces` (NuGet) | 6.0.0 | `Assets/Packages/` | MIT | https://www.nuget.org/packages/Microsoft.Bcl.AsyncInterfaces |
| `Microsoft.Bcl.TimeProvider` (NuGet) | 8.0.0 | `Assets/Packages/` | MIT | https://www.nuget.org/packages/Microsoft.Bcl.TimeProvider |
| `System.ComponentModel.Annotations` (NuGet) | 5.0.0 | `Assets/Packages/` | MIT | https://www.nuget.org/packages/System.ComponentModel.Annotations |
| `System.Runtime.CompilerServices.Unsafe` (NuGet) | 6.0.0 | `Assets/Packages/` | MIT | https://www.nuget.org/packages/System.Runtime.CompilerServices.Unsafe |
| `System.Threading.Channels` (NuGet) | 8.0.0 | `Assets/Packages/` | MIT | https://www.nuget.org/packages/System.Threading.Channels |
| `jp.hadashikick.vcontainer` | 1.19.0 | `Assets/Plugins/VContainer` | MIT | https://github.com/hadashiA/VContainer |
| `com.coplaydev.unity-mcp` (MCP for Unity) | 10.3.0 | `Assets/Plugins/MCPForUnity` | MIT | https://github.com/CoplayDev/unity-mcp |
| `com.coffee.ui-particle` (UI Particle) | 4.15.1 | `Assets/Plugins/UIParticle` | MIT | https://github.com/mob-sakai/ParticleEffectForUGUI |
| `dmitry-ivashenko.statefului` (StatefulUI) | 1.0.8 | `Assets/Plugins/StatefulUI` | MIT | https://github.com/dmitry-ivashenko/StatefulUI |
| GPM UI | 2.11.0 | `Assets/GPM/UI` | MPL-2.0 | https://github.com/nhn/gpm.unity |
| GPM Common | 2.4.0 | `Assets/GPM/Common` | MPL-2.0 | https://github.com/nhn/gpm.unity |
| GPM CacheStorage | 1.4.0 | `Assets/GPM/CacheStorage` | MPL-2.0 | https://github.com/nhn/gpm.unity |

- 각 플러그인 폴더에 원본 라이선스 파일이 들어 있습니다.
- 동봉된 소스는 원본을 수정하지 않은 그대로입니다. GPM 소스는 MPL-2.0에 따라 수정하지 않고 사용합니다.

### 별도로 설치해야 하는 패키지

Unity 공식 패키지는 `.unitypackage`에 넣을 수 없습니다. Package Manager에서 설치하세요.

| 패키지 | 버전 | 설치 위치 |
|---|---|---|
| `com.unity.inputsystem` | 1.20.1 | Package Manager › Unity Registry |
| `com.unity.ugui` | 2.0.0 | Package Manager › Unity Registry (새 프로젝트에는 보통 이미 들어 있음) |
| `com.unity.nuget.newtonsoft-json` | 3.2.2 | Package Manager › + › Install package by name… (MCP for Unity에 필요) |

**Player Settings › Active Input Handling**을 *Input System Package*(또는 *Both*)로 설정하세요.

## 설치

1. 위의 Unity 공식 패키지를 설치하고 Active Input Handling을 설정합니다.
2. **Assets › Import Package › Custom Package…**에서 `UIFramework_<버전>.unitypackage`를 엽니다.
3. 가져오기 창에서 **이미 프로젝트에 있는 플러그인 폴더는 체크를 해제**하고 Import합니다.
   - UniTask, R3, VContainer, MCP for Unity, UI Particle, StatefulUI를 이미 **Package Manager(UPM)로 설치**했다면, `Assets/Plugins` 아래 해당 폴더(`UniTask`, `R3.Unity`, `VContainer`, `MCPForUnity`, `UIParticle`, `StatefulUI`)의 체크를 반드시 해제하세요. 같은 어셈블리가 두 번 생겨 컴파일 오류가 납니다.
   - R3 NuGet DLL을 이미 NuGetForUnity 등으로 설치했다면 `Assets/Packages`의 체크를 해제하세요.
   - GPM이 이미 `Assets/GPM`에 있으면 같은 GUID라 덮어써집니다. 버전이 다르면 체크를 해제하세요.
   - **필수 의존성:** `UIFramework.StatefulUI`는 StatefulUI가, `UIFramework.Samples`는 StatefulUI·UI Particle·GPM이 있어야 컴파일됩니다. 플러그인 폴더는 같은 플러그인을 UPM으로 이미 설치한 경우에만 해제하세요. StatefulUI를 아예 쓰지 않으려면 `Assets/UIFramework/StatefulUI`와 `Assets/UIFramework/Samples`를, UI Particle을 쓰지 않으려면 `Assets/UIFramework/Samples`를 함께 해제하세요.
4. 컴파일이 끝나면 `Assets/UIFramework/Samples/InventoryDemo.unity`를 열어 Play로 확인합니다.

## 어셈블리

| 어셈블리 | 폴더 | 참조 | 비고 |
|---|---|---|---|
| `UIFramework` | `Runtime/` | `UniTask`, `VContainer`, `Unity.InputSystem`, R3 DLL | 코어: 계약, `Navigator`, `ViewRegistry`, `RegistryViewLoader`, `BackInput`, `ReactiveList<T>`. GPM에 의존하지 않습니다 |
| `UIFramework.InfiniteScroll` | `InfiniteScroll/` | `UIFramework`, `gpm_ui`, `UnityEngine.UI`, R3 DLL | `ListView<T>`, `IListItemView<T>`, `ListItem`. GPM을 참조하는 유일한 어셈블리입니다 |
| `UIFramework.StatefulUI` | `StatefulUI/` | `StatefulUI.Runtime`, `R3.Unity`, `UniTask`, `UnityEngine.UI`, R3 DLL | StatefulUI 어댑터(`StatefulComponentRoles`). 코어를 참조하지 않으며, 네임스페이스는 `UIFramework`입니다 |
| `UIFramework.Samples` | `Samples/` | `UIFramework`, `UIFramework.InfiniteScroll`, `UIFramework.StatefulUI`, `StatefulUI.Runtime`, `Coffee.UIParticle`, `R3.Unity`, `UniTask`, `VContainer`, `Unity.InputSystem`, `UnityEngine.UI`, R3 DLL | 인벤토리 데모. 자동 참조되지 않습니다 |

## 빠른 시작

1. `Samples/InventoryDemo.unity`를 열고 Play를 누릅니다.
   - 흐름: Home → Inventory(아이템 1000개, 추가/삭제) → 아이템 상세 팝업(풀링) → 삭제 시 확인 팝업.
   - 모든 단계에서 Esc로 뒤로 갈 수 있습니다.
2. 직접 UI를 만들 때는 다음 순서로 진행합니다.
   - **View:** View 인터페이스(`IScreenView` 또는 `IPopupView`)를 선언합니다. 입력은 R3 `Observable<T>`로, 화면 갱신은 표시 메서드로 노출합니다. 구현은 프리팹 루트의 MonoBehaviour에 둡니다.
   - **Presenter:** 일반 C# 클래스 `Presenter`를 작성합니다. 생성자로 View와 서비스를 받고, 팝업이면 인자와 `PopupResult<TResult>`도 받습니다.
   - **레지스트리:** **Create › UIFramework › View Registry**로 만들고 프리팹을 추가합니다. 인스턴스를 재사용하려면 `pooled`를 켜고 `maxSize`를 정합니다.
   - **등록:** `LifetimeScope`에 모두 등록합니다.

```csharp
protected override void Configure(IContainerBuilder builder)
{
    builder.RegisterInstance(registry);
    builder.Register<IViewLoader, RegistryViewLoader>(Lifetime.Singleton);
    builder.RegisterInstance(new UILayers(screenLayer, popupLayer));
    builder.Register<Navigator>(Lifetime.Singleton);
    builder.RegisterEntryPoint<BackInput>().WithParameter(uiInput.cancel.action); // InputSystemUIInputModule의 UI/Cancel
    builder.RegisterView<IHomeScreenView, HomeScreenPresenter>();
    builder.RegisterView<IConfirmPopupView, ConfirmPopupPresenter>();
}
```

```csharp
await navigator.PushAsync<IHomeScreenView>();
bool ok = await navigator.ShowPopupAsync<IConfirmPopupView, string, bool>("삭제할까요?");
await navigator.BackAsync(); // 맨 위 팝업부터 닫고, 그다음 화면을 꺼냄. 루트 화면에서는 아무것도 하지 않음
```

3. 리스트는 아이템 프리팹 루트에 `ListItem`과 `IListItemView<T>` 구현을 둡니다. 그다음 `new ListView<T>(scrollRect).Bind(reactiveList)`로 연결합니다.
   - `ItemClicked`는 `(Index, Item)`을 내보냅니다.
   - `ScrollTo(index)`로 원하는 위치로 스크롤합니다.

## StatefulUI 어댑터

StatefulUI의 `StatefulComponent`로 View를 구현할 때 쓰는 확장 메서드입니다(`UIFramework.StatefulUI` 어셈블리, `using UIFramework;`). View 인터페이스와 Presenter는 그대로 두고 View 구현만 바꿉니다. 샘플 `ItemDetailPopupView`가 이 방식이며, `ItemDetailPopupPresenter`는 바뀌지 않았습니다.

| 메서드 | 반환 | 설명 |
|---|---|---|
| `OnClickAsObservable(role)` | `Observable<Unit>` | 버튼 클릭 |
| `OnToggleAsObservable(role)` | `Observable<bool>` | 토글 값이 바뀔 때만 내보냅니다(구독할 때 현재 값을 내보내지 않음) |
| `GetToggleByRole(role)` | `Toggle` | 토글 컴포넌트 (예: `SetIsOnWithoutNotify`) |
| `SetTextByRole(role, value)` | `void` | Text 또는 TextMeshPro의 텍스트 |
| `SetImageByRole(role, sprite)` | `void` | Image의 스프라이트 |
| `SetStateAsync(role, ct)` | `UniTask` | State를 적용하고, 애니메이션이 있으면 그 길이만큼 실시간으로 기다립니다. 취소하면 `OperationCanceledException` |

```csharp
[SerializeField] StatefulComponent stateful;

public Observable<Unit> CloseClicked => stateful.OnClickAsObservable(ButtonRole.Close); // 프로젝트의 Role enum
public void SetName(string name) => stateful.SetTextByRole(1, name);                     // 또는 int
```

- **Role:** 모든 메서드는 `int`와 enum을 모두 받습니다. StatefulUI가 프로젝트에 생성한 Role enum(`ButtonRole` 등)을 넘기거나 `int` 상수를 쓰세요.
- **패키지에는 Role enum이 없습니다:** StatefulUI는 Role 속성이 붙은 enum 중 프로젝트 전체에서 처음 찾은 하나만 씁니다. 패키지가 enum을 넣으면 프로젝트의 enum과 충돌하므로 넣지 않았습니다. 샘플은 `ItemDetailRoles`의 `int` 상수를 쓰므로 인스펙터에서는 Role이 `Unknown`으로 보입니다.
- **`SetStateAsync` 대기:** 반복하지 않는 애니메이션 클립(`Animation` › `StartAnimation`)의 길이만큼만 기다립니다. 다른 State는 바로 완료됩니다. 취소하면 기다림만 멈추고, 이미 적용된 State와 재생 중인 클립은 그대로입니다.
- **없는 Role:** `InvalidOperationException`을 던집니다(`SetStateAsync`는 반환된 `UniTask`로 전달). StatefulUI가 생성하는 확장 메서드(로그를 남기고 null 반환)와 다릅니다.
- **토글 버그:** StatefulUI 1.0.8의 `GetItem<ToggleReference>`는 항상 null을 돌려줍니다(라이브러리 버그). `GetToggleByRole`을 쓰세요.
- **현지화:** 텍스트를 코드로 채우는 View는 `StatefulComponent`의 `LocalizeOnEnable`을 끄세요. 켜 두면 현지화 제공자가 없을 때 텍스트가 `---`로 바뀝니다.
- **조회 방식:** 어댑터는 `StatefulComponent`의 공개 리스트(`Buttons`, `Toggles`, `Texts`, `Images`, `States`)에서 Role을 찾습니다. StatefulUI를 업그레이드할 때 이 필드가 그대로인지 확인하세요.

## UI Particle

프레임워크 코드는 따로 없습니다. View가 `UIParticle`을 직렬화 필드로 갖고, 연출 메서드에서 `Play()`를 호출합니다. 샘플 `InventoryScreenView.PlayAddEffect()`는 Add를 누를 때마다 짧은 버스트를 재생하고, Presenter는 `view.PlayAddEffect()`만 호출합니다.

- `UIParticle.Play()`는 멈췄거나 일시정지된 파티클만 다시 시작합니다. 버스트가 끝나기 전에 다시 호출하면 처음부터 다시 재생되지 않습니다.

## 규칙

- **`Presenter.Initialize`:** 모든 표시 값을 설정해야 합니다. 풀링된 View는 이전에 열었을 때의 상태를 그대로 갖고 있습니다.
- **`IListItemView<T>.Bind`:** Awake/Start에서 만든 상태에 의존하면 안 됩니다. GPM은 복제본을 활성화하기 전에 바인딩합니다.
- **View 컴포넌트 위치:** 프리팹 루트에 둡니다.
- **로더 완료:** `IViewLoader.LoadAsync`는 반드시 완료되거나 `ct`를 따라야 합니다. **완료되지 않는 로더가 있으면 뒤로 가기가 막힙니다**(`pendingOpens` 보호 장치).
- **뒤로 가기와 종료:** 열린 팝업을 뒤로 가기로 닫으면 결과는 `default(TResult)`입니다. `Navigator`를 Dispose하면 팝업을 기다리던 코드는 `OperationCanceledException`을 받습니다.
- **`PopAsync`:** 꺼낸 화면 위의 팝업은 닫지 않습니다. 팝업부터 닫는 `BackAsync`를 쓰거나, 팝업을 먼저 닫은 뒤 꺼내세요.
- **`RegisterView` 위치:** `Navigator`를 만드는 컨테이너 스코프와 같은 스코프에서 호출하세요. `Navigator`는 생성될 때 바인딩을 읽기 때문에, 자식 스코프에서 등록하면 보이지 않습니다.
- **Android 뒤로 가기:** Esc와 같고, Input System의 `UI/Cancel` 액션으로 처리됩니다.
- **Passive View 예외:** `BindItems(ReactiveList<T>)` 하나뿐입니다. 모델이 가진 리스트를 바인딩 용도로만 View에 넘깁니다.
- **`SetFilter`:** ListView가 관리하는 `InfiniteScroll`에서는 쓸 수 없습니다. Bind/Reset 때 `ClearData`가 필터를 지웁니다.

## 참고

- **입력:** **Player Settings › Active Input Handling**을 *Input System Package*(또는 *Both*)로 설정하고, `EventSystem`에는 `InputSystemUIInputModule`을 쓰세요.
- **VContainer와 UniTask:** VContainer의 UniTask 연동(`IAsyncStartable` 등, `VCONTAINER_UNITASK_INTEGRATION`)은 UniTask가 Package Manager 패키지일 때만 켜집니다. 이 패키지처럼 UniTask가 `Assets/Plugins`에 있으면 꺼집니다. UIFramework는 이 기능을 쓰지 않습니다. 필요하면 UniTask를 Package Manager로 설치하고, 가져올 때 `Assets/Plugins/UniTask`의 체크를 해제하세요.
- **VContainer 스크립트 템플릿:** 새로 만든 `*LifetimeScope.cs` 파일(`.meta`가 아직 없는 파일)은 VContainer의 ScriptTemplateModifier가 템플릿으로 덮어씁니다. `.meta`와 함께 복사하거나 가져오세요(`.unitypackage`로 가져오면 함께 들어옵니다). 또는 `VContainerSettings` 에셋의 `DisableScriptModifier`를 켜세요.
- **MCP for Unity:** Claude Code, Cursor 같은 AI 도구가 Unity 에디터를 다루게 해 주는 도구입니다. 서버는 **Window › MCP for Unity**에서 시작합니다. UIFramework는 MCP에 의존하지 않으므로, 쓰지 않으면 가져올 때 `Assets/Plugins/MCPForUnity`의 체크를 해제해도 됩니다. 이 경우 Newtonsoft Json도 설치할 필요가 없습니다.
- **UI Particle:** 처음 로드될 때 설정 에셋 `Assets/ProjectSettings/UIParticleProjectSettings.asset`을 만들고 **Player Settings › Preloaded Assets**에 등록합니다. 프로젝트에 커밋하세요. `Assets/Plugins`에 있으면 컴포넌트 아이콘만 기본 아이콘으로 보이고 동작에는 차이가 없습니다.
- **StatefulUI:** 처음 로드될 때 `Assets/StatefulUISupport/Scripts`에 Role enum과 `StatefulView` 등 지원 스크립트를 만듭니다. 이 스크립트들은 프로젝트마다 따로 관리되고 Role을 추가할 때 수정되므로 패키지에 넣지 않았습니다. 프로젝트에 커밋하세요.

## 변경 이력 (Changelog)

- **0.3.0**
  - `UIFramework.StatefulUI` 어댑터를 추가했습니다: `StatefulComponent`용 Role 기반 확장 메서드(`int`/enum, R3 클릭·토글 스트림, 텍스트·이미지 설정, `SetStateAsync`).
  - 샘플: 아이템 상세 팝업을 `StatefulComponent`로 다시 구현했습니다(즐겨찾기 별 State, Presenter 변경 없음). 인벤토리 Add에 UI Particle 버스트를 추가했습니다.
  - `IInventoryScreenView`에 `PlayAddEffect()`를 추가했습니다.
- **0.2.2**
  - UI Particle 4.15.1, StatefulUI 1.0.8 동봉(원본 MIT 라이선스 포함).
- **0.2.1**
  - MCP for Unity 10.3.0 동봉(원본 MIT 라이선스 포함). 필요한 Unity 패키지에 `com.unity.nuget.newtonsoft-json`을 추가했습니다.
  - 릴리즈 파일 이름을 `UIFramework_<버전>.unitypackage`로 고정했습니다.
- **0.2.0**
  - 서드파티 플러그인 동봉: UniTask, R3(Unity 확장 + NuGet DLL), VContainer, GPM. 각 원본 라이선스를 함께 넣었습니다.
  - 문서를 한국어로 바꾸고, 가져오기 안내(이미 설치된 플러그인은 체크 해제)를 추가했습니다.
- **0.1.0** – 첫 MVP.
