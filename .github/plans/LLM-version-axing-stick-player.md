## Plan: 在 LLM_version 導入 Axing Stick 玩家

以目前 `LLM_version` 為唯一工作分支，先固定 Git/GitHub 基線，再選定可解析的 Axing Prefab，最後保留 `PlayerManger` 作為遊戲邏輯根，將 Axing 接成視覺子物件並由玩家狀態驅動 Animator。分階段實作和驗證；第一階段不碰無關場景／設定變更，任何來源不明的工作目錄差異都先保留。

**Steps**

**Phase 1：Git 與資產基線**
1. 確認當前分支為 `LLM_version`，記錄 HEAD、`origin/LLM_version` tracking 狀態、staged/unstaged/untracked 清單；本機目前已知 HEAD 為 `5a320782`，遠端追蹤分支在先前查詢中同 commit。GitHub repo 是 `deuk66/TimberIdle`、default branch 為 `main`；`main` 與 LLM_version 有大量歷史差異，這次不合併、不切分支、不推送。
2. 在修改前重新檢查 Axing 相關檔案與 `Assets/Scenes/menu.unity` 的 diff。已知工作目錄有使用者新增的 menu 場景 Axing 實例及資產狀態；這些不可當成我可清理的產物。前次 Prefab 工具誤呼叫造成的 Console 錯誤亦須保留為背景紀錄，不再用會儲存的 Prefab 命令讀取。
3. 只讀追查 model Prefab 的巢狀 Axe source GUID `58ff9614239dedc40bfb5eecc596d16f` 是否能在專案中解析；比較兩份 Prefab、Controller 的 GUID、Avatar、Animator 和 local transform。來源未證實前不把任一份 Prefab 複製覆蓋另一份。

**Phase 2：最小替換實作**
4. 在 `PlayerManger` 保留目前邏邏輯根物件，加入一個序列化的視覺 Prefab 引用；只在沒有 Axing 視覺子物件時建立一次，並以明確 local position/rotation/scale 校正骨架，不再自動生成 KayKit 模型。
5. 停用 `PlayerManger.SetupCharacterAnimation()` 對 Animator Avatar 的 KayKit 強制覆寫與 KayKit PlayableGraph；改以 Prefab 自帶 Avatar/Controller 作為唯一動畫來源。確認 `status` 語意後，由 Idle/移動/砍樹狀態設定 Animator 參數；砍樹完成時允許立即轉移至 Run，並保留 clip/控制器需要的正常回 Idle 行為。
6. 不替換或重構 `PlayerManger` 的移動、格位判定、旋轉、背包和砍樹邏輯；確認 Animator Root Motion 維持關閉，避免動畫驅動邏輯根 Transform。
7. 驗證 `GameManager2.CreateWorldSystems()` 和 `PlayerUpgrades.AddPlayer()` 複製整個玩家時，模型不重複生成；若 Prefab 欄位複製正常，這兩處不改。只有測試證明缺失時才做窄幅補接。

**Phase 3：驗證與整合**
8. 先完成 C# 編譯與靜態資產／Animator 檢查，再由使用者確認後進 Play Mode 驗證第一世界的出生位置、移動朝向、砍樹中斷轉移、房屋隱藏。
9. 再測試解鎖世界、額外玩家升級、存檔載入後每位玩家均只有一個 Axing 模型且根位置沒有跳動。若需要修改場景 Prefab 引用，先保存一份可辨識的差異，且不覆蓋既有使用者場景修改。
10. 收尾檢查 Git diff，確認修改僅限經同意的玩家腳本、選定 Prefab/Animator/必要資產；回報分支仍為 `LLM_version`、測試結果、未處理風險。絕不自行 commit/push。

**Execution workflow**

- 每完成一個可獨立確認的小階段，立即執行以下順序：儲存所有本階段檔案 → 更新完整計畫與接手紀錄 → 取得相關 diff/status → 只加入本階段的目標檔案 → 在 `LLM_version` 建立 Git commit。
- Commit 前必須確認沒有把既有使用者修改、`Logs/`、`menu.unity` 或無關檔案混入。若難以區分，先停止並回報，不自行清理或還原。
- Commit 不含敏感資訊；預設只提交已完成、可驗證的變更，不提交半成品或已知會破壞編譯的內容；若某步驟因環境限制無法驗證，明確標記為未驗證並只提交紀錄／已驗證檔案。
- 每次提交後更新接手紀錄的 HEAD、已完成項目、驗證結果、未完成項目與下一步；同時更新完整計畫中的對應階段狀態。
- 不自行切換分支、不 fetch/pull、不 push、不 merge 或 rebase，也不改動 `main`。

**Relevant files**
- `Assets/PlayerManger.cs` — `CreatePlayerModel()`、`SetupCharacterAnimation()`、`UpdateCharacterAnimation()`、`TryStartChopping()`、`UpdateChopping()`；玩家根位移與旋轉由此類管理。
- `Assets/GameManager2.cs` — `CreateWorldSystems()` 複製多世界玩家。
- `Assets/PlayerUpgrades.cs` — `AddPlayer()` 複製額外玩家。
- `Assets/GameManager.cs` 與 `Assets/Scenes/GameScene.unity` — 第一世界玩家綁定、序列化根物件及場景引用；只有欄位綁定需要時才修改場景。
- `Assets/model/axing_stick 2 1.prefab`、`Assets/Resources/StickModel/axing_stick 2.prefab` 及各自 `.meta` — 候選視覺 Prefab，GUID 與內容不同。
- `Assets/model/stickanimation.controller`、`Assets/Resources/StickModel/stickanimation.controller` — 名稱相同但 GUID/轉場內容不同；兩個候選 Prefab 目前都引用 model Controller。
- `Assets/model/Idle.anim`、`Assets/model/Run.anim`、`Assets/model/axe_clip.fbx.meta` — 動畫根骨軌道與匯入設定；model Prefab Animator Root Motion 已確認關閉。
- `Assets/Scenes/menu.unity` — 有使用者新增 Axing 實例的工作目錄變更，需保護，不預設修改或儲存。
- `ProjectSettings/EditorBuildSettings.asset` — 場景已在建置清單中；除非驗證需要，保持不變。

**Verification**
1. 修改前：`git status --short --branch --untracked-files=all`、`git diff --` 指定相關路徑；與 GitHub `LLM_version` HEAD 比對，不做 fetch/pull/push。
2. 資產檢查：查 source GUID 是否存在、Prefab Animator/Avatar/Controller 引用、local transform、Root Motion、Controller `status` 轉場；避免使用 `prefab save_contents` 等會寫入資產的命令。
3. 程式檢查：Unity Pipeline `script recompile --wait` 或可用的 compile 檢查；確認 Console 沒有新增編譯錯誤。
4. 行為檢查：Editor Play Mode 確認角色不因 Animator 帶動根位移；砍樹動作能在完成瞬間切到 Run；移動、房屋隱藏、多世界與額外玩家複製正常。Play Mode 前記錄場景 dirty 狀態，結束後不擅自保存使用者場景。
5. 最後檢視 staged/unstaged/untracked diff，確保沒有把原先使用者變更或前次工具副作用混入無關修正。

**Decisions**
- 唯一目標分支是 `LLM_version`；GitHub `main` 僅作遠端背景，不從 main cherry-pick/merge。
- 架構選擇：保留 `PlayerManger` 作邏輯根，Axing Prefab 作視覺子物件；不以角色 Prefab 直接替換含有遊戲狀態的玩家根物件。
- 動畫以 Prefab 自帶 Animator Controller 為唯一權威，不同時並行 PlayableGraph 和 Animator Controller。
- 暫不決定兩份候選 Prefab 的正式來源，先確認巢狀 `Axe_v1` GUID 是否存在、是否必須保留手持斧頭，再選定；不能因 Resources 路徑方便就忽略其缺少斧頭的差異。
- 目前動畫 Controller/clip 已有前一輪工作區修改；執行計畫前必須先以 Git diff 確認並保留，不可重置或覆寫使用者同檔修改。

**Progress**

- `[completed]` 已建立完整計畫與接手紀錄。
- `[completed]` 已確認目前分支為 `LLM_version`，local/remote 均為 `d8f53853b160`。
- `[completed]` 已建立規則提交 `d3e8e9f`。
- `[pending]` Phase 1 資產與工作目錄基線檢查。
- `[pending]` Phase 2 `PlayerManger` 最小替換。
- `[pending]` Phase 3 編譯與 Play Mode 驗證。

**Progress update**

- `[completed]` Phase 1 Git／資產基線與 nested Axe source 查核。
- `[completed]` 已確認 Axing 資產候選中的 `Axe_v1` source reference 位於 Resources Prefab；正式執行優先載入該 Prefab。
- `[completed]` `PlayerManger.cs` 最小 Axing 視覺整合已提交為 `cb1ab51`。
- `[completed]` Unity 編譯驗證成功，沒有新增編譯錯誤。
- `[pending]` 驗證額外玩家與多世界複製後只產生一個 Axing 視覺模型。
- `[pending]` Play Mode 驗證 Idle／Run／Chopping、砍樹中斷、根位移與房屋隱藏。

**Runtime handoff**

- 已確認 Unity 編譯成功，Axing 視覺整合能讓玩家執行。
- 已確認 `GameScene` Runtime 找到 4 位 `PlayerManger`；目前第一位玩家只有 1 個 Axing 子物件、Animator 正常、Root Motion 關閉。
- 執行驗證交由使用者在 Unity Editor 完成：逐一確認複製玩家、動畫狀態、砍樹轉換、移動、房屋隱藏與根位移。

**Axe progress**

- `[completed]` 已確認原巢狀 `Axe_v1` source GUID 缺失，並修正為現有 `Axe.FBX` Resources 資產。
- `[completed]` `PlayerManger` 已自動移除 Missing Prefab 節點並掛載可見斧頭到 RightHand。
- `[completed]` Unity 編譯與冷啟動 Runtime 驗證成功；第一世界玩家可見斧頭且無 Missing 節點。
- `[pending]` 解鎖世界與額外玩家複製後的斧頭可見性。
- `[pending]` 砍樹動畫、斧頭位移與最終視覺調整。

**Latest handoff snapshot**

- Branch/HEAD: `LLM_version` / `9a55e50`；remote `56c414f`；ahead 5。
- Completed: Axing model integration, Animator status control, Root Motion off, missing Axe prefab replacement, URP Wood/Metal colors.
- Verified: compile success, GameScene cold start, visible axe on first player, no missing axe in that player, normal movement and no abnormal drift.
- Pending: world/player cloning axe visibility, chopping pose/axe placement, exact warning seen when clicking the runtime axe.
- Protected: no scene save/diff; do not commit Logs, UserSettings, or unrelated ProjectSettings changes.
- Next window should start by rechecking Git status and the Unity Console warning, then test clone worlds/extra players and update both planning files after each verified step.
