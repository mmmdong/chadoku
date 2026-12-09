# UIFramework

Unity용 Passive View MVP UI 프레임워크입니다.

- VContainer가 Presenter를 생성합니다.
- View는 입력을 R3 스트림으로 내보냅니다.
- UniTask 기반 Navigator가 화면 스택과 모달 팝업 스택을 관리하고, 팝업 결과를 `await`로 돌려줍니다.
- `ReactiveList<T>`를 GPM InfiniteScroll에 연결합니다.

- **버전:** 0.2.0
- **Unity:** 6000.3.29f1

## 패키지 구성

`UIFramework.unitypackage` 하나에 프레임워크와 필요한 서드파티 플러그인이 모두 들어 있습니다.

| 경로 | 내용 |
|---|---|
| `Assets/UIFramework/` | UIFramework 본체 (Runtime, InfiniteScroll, Samples, 이 문서) |
| `Assets/Plugins/UniTask/` | UniTask |
| `Assets/Plugins/R3.Unity/` | R3 Unity 확장 (`R3.Unity`) |
| `Assets/Plugins/VContainer/` | VContainer |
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

**Player Settings › Active Input Handling**을 *Input System Package*(또는 *Both*)로 설정하세요.

## 설치

1. 위의 Unity 공식 패키지를 설치하고 Active Input Handling을 설정합니다.
2. **Assets › Import Package › Custom Package…**에서 `UIFramework.unitypackage`를 엽니다.
3. 가져오기 창에서 **이미 프로젝트에 있는 플러그인 폴더는 체크를 해제**하고 Import합니다.
   - UniTask, R3, VContainer를 이미 **Package Manager(UPM)로 설치**했다면, `Assets/Plugins/UniTask`, `Assets/Plugins/R3.Unity`, `Assets/Plugins/VContainer`의 체크를 반드시 해제하세요. 같은 어셈블리가 두 번 생겨 컴파일 오류가 납니다.
   - R3 NuGet DLL을 이미 NuGetForUnity 등으로 설치했다면 `Assets/Packages`의 체크를 해제하세요.
   - GPM이 이미 `Assets/GPM`에 있으면 같은 GUID라 덮어써집니다. 버전이 다르면 체크를 해제하세요.
4. 컴파일이 끝나면 `Assets/UIFramework/Samples/InventoryDemo.unity`를 열어 Play로 확인합니다.

## 어셈블리

| 어셈블리 | 폴더 | 참조 | 비고 |
|---|---|---|---|
| `UIFramework` | `Runtime/` | `UniTask`, `VContainer`, `Unity.InputSystem`, R3 DLL | 코어: 계약, `Navigator`, `ViewRegistry`, `RegistryViewLoader`, `BackInput`, `ReactiveList<T>`. GPM에 의존하지 않습니다 |
| `UIFramework.InfiniteScroll` | `InfiniteScroll/` | `UIFramework`, `gpm_ui`, `UnityEngine.UI`, R3 DLL | `ListView<T>`, `IListItemView<T>`, `ListItem`. GPM을 참조하는 유일한 어셈블리입니다 |
| `UIFramework.Samples` | `Samples/` | `UIFramework`, `UIFramework.InfiniteScroll`, `R3.Unity`, `UniTask`, `VContainer`, `Unity.InputSystem`, `UnityEngine.UI`, R3 DLL | 인벤토리 데모. 자동 참조되지 않습니다 |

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
- **Unity MCP:** Unity MCP(MCP for Unity)는 개발할 때만 썼습니다. UIFramework는 MCP에 의존하지 않습니다.

## 변경 이력 (Changelog)

- **0.2.0**
  - 서드파티 플러그인 동봉: UniTask, R3(Unity 확장 + NuGet DLL), VContainer, GPM. 각 원본 라이선스를 함께 넣었습니다.
  - 문서를 한국어로 바꾸고, 가져오기 안내(이미 설치된 플러그인은 체크 해제)를 추가했습니다.
- **0.1.0** – 첫 MVP.
