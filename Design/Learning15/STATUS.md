## 第五关用户手摆地图 · 角色碰撞修正

保留用户修改后的第五关场景。修复默认角色显示网格大于实际胶囊导致的陷地／插墙；二维角色改为从三维胶囊投影尺寸。带布局组件的场景启动时自动登记手动复制的墙和蓝块，补上本关13个遗漏墙体。实际用户场景的落地、复制墙阻挡、切换和重置检查通过。详见 [PLAYER_COLLISION_FIX.md](PLAYER_COLLISION_FIX.md)。

## 第五关最新版本 · 用户重画与关卡画板

第五关现已按用户重画图重做，前版“接住之后”的强制承接条件已取消。蓝块下降碰红刺合成灰块，暂停在半空的灰块可以直接推动。左侧竖条改为黄墙，横向绿色条为门，出口位于左上；中央双侧红刺柱与右侧蓝带／黄色基座按图落地。两种开关分配均完成真实通关，含一条穿蓝色纸带返回左区的路线。

增加 **Fanhua → 关卡画板**：Scene视图涂格／拖矩形，自动生成、连线并试玩；布局与生成物体一起保存在第五关场景中。使用见 [LEVEL_AUTHORING_GUIDE.md](LEVEL_AUTHORING_GUIDE.md)，地图见 [LEVEL05_USER_SKETCH.md](LEVEL05_USER_SKETCH.md)。以下均为历史记录，有冲突以本节及最新稿为准。

## 2026-11-30 · 第五关按用户草图替换

第五关改为「接住之后」：左移一列落灰、及时展开翻花承接、灰石与纸体交换占据两个开关，开启左侧长绿门。两种分配均已完成实际通关验证；漏接、迟接、半空灰块推动受阻、灰块推动撤回与单开关不放行一并检查。施工与参考操作见 [LEVEL05_USER_SKETCH.md](LEVEL05_USER_SKETCH.md)。第1—4关和第6—10关场景未在本次覆盖。灰石推动为共用规则变更。

以下为此前记录；其中“第1—5关保持原样”已由本次第五关替换更新。

# 存档状态 · 翻花核心重做 R2

第6—10关已替换为R2翻花核心灰盒；不再使用独立蓝块或独立红反应格。第1—5关场景保持原样，等待人工反馈；第11—15关未施工。

第06/08/10关按至少5次有效机制操作设计。严格合并连续拉伸／同截面连续推拉后，参考解分别为7/8/8次；水平双排构形分支搜索下界为6/6/8。搜索不是所有颜色反应与连续物理输入的全局最短解证明。

新五关Play模式通关、指定绕解失败分支、撤回和重开检查通过：LEARNING_REVISION_TWO_PASSED。两处机制修复为蓝侧推动分派和蓝色斜接纸体的可进入判定。最终回归结果与日志在本轮完成后附录。

入口不变：Fanhua > Learning 15 > Open Levels 06-10。原庭院与旧关卡不覆盖。

验收说明：NEXT_FIVE_ACCEPTANCE.md；新初态施工图：NextFive-Maps.svg；数据与构形搜索：Revision2/ShapeChallenges.json、Revision2/ConstructionSearch.json；旧交接稿：Revision2/PREVIOUS_ACCEPTANCE.md。

最终回归：前5关 `LEARNING_FIVE_PASSED`，机制实验室 `FANHUA_MECHANISM_LAB_PASSED`。日志分别为 ValidationLogs/LearningRevision2-FirstFive.log、ValidationLogs/LearningRevision2-Mechanisms.log。新关通关日志为 ValidationLogs/LearningRevision2-PlayMode.log。操作计数只存在于策划与验证输出，运行时出口没有读取它。


## 第六关柱体对齐修复

首根上挡柱取消0.75格裁切，恢复整格边界；下挡柱由X=5移至X=6，延长柱底低位纸路。参考解仍为7次机制操作，构形用量8/10。修复版6—10实机验证、受阻不越格、无纸体直达出口检查、撤回和重开全部通过（ValidationLogs/Learning06-GridAlignment.log）。


## 连续纸面碰撞与局部回正修复

局部抬升不再强行移动同高度整段；拉伸与推移统一检查连续双色纸面的斜边。新增细小角部障碍回归，预览、应用均拒绝穿透，失败不改变各截面。第十关末道上挡柱移至X=8，消除旧判定漏掉的真实斜边碰撞。06/08/10参考解更新为6/7/7次，双排构形搜索下界5/5/7次。

截图位置已用实际下侧向上推输入复现并回归：局部抬升成功，角色在斜边尚占下一格时原地推纸，不强制走入纸面。

验证结果：后五关 LEARNING_REVISION_TWO_PASSED；新增实际下侧向上推、斜角障碍及失败不变形回归均通过；机制实验室 FANHUA_MECHANISM_LAB_PASSED。日志位于ValidationLogs/LearningPaper-ContinuousCollision.log、LearningPaper-Mechanisms.log。

最终前五关回归：LEARNING_FIVE_PASSED（ValidationLogs/LearningPaper-FirstFive.log）。修复已保存；编辑器连接超时，未能代为刷新当前窗口。

## 第七关：门也是台阶

上一版双颜色接收点未达到推理目标，已替换为中性纸体机关控制同一门的打开与复位。先穿过门洞，再让门成为通往左上出口的踏面。无收回或单翻花资源复用要求。第八关与第十关重复的反馈仍待处理。详细布局及验收见 NEXT_FIVE_ACCEPTANCE.md。

验证：第七关 LEARNING_SEVEN_PASSED，前五关 LEARNING_FIVE_PASSED。日志：ValidationLogs/Learning07-GateAsStep.log、Learning07-FirstFiveRegression.log。仅写回第七关场景，其他关卡场景未更新。

## 第七关第三轮：冲突设计稿（尚未施工）

用户否定“双展开”方案的思考量，要求以第一版推箱终关的多物件时机与顺序为基准。新增 LEVEL07_CONFLICT_DRAFT.md，研究两箱一翻花与全局下落的依赖链。当前 Learning07 场景仍是上轮版本，不代表本轮设计已落地。

实际模拟启用 cohesiveBlue，不能用普通水横向分流作为现成功能。独立落物承托探针 LEARNING07_CONFLICT_CORE_PASSED，证明高位接住／落底堵路／早暂停可补救／晚安装不抬石的因果；尚未证明翻花合法造形、操作站位及完整通关链。探针：Assets/Editor/ProbeLearningSevenConflict.cs；日志：ValidationLogs/Learning07-ConflictCore.log。

用户补充：独立可推块与翻花展开材料同色同属性。第三轮草案已加入统一材料约束，A/B暂定黄色实体块；不使用无属性普通箱豁免蓝色、红色、灰色规则。场景尚未施工，材料一致性尚未验收。

## 第七关第三轮施工完成：两黄块与翻花承托

Learning07 已替换上轮双展开版本。A/B为黄色可推实体，C为一条蓝黄翻花，独立蓝红材料形成灰石F。实际布局与参考路线以 NEXT_FIVE_ACCEPTANCE.md 第07节为准；LEVEL07_CONFLICT_DRAFT.md保留设计推导，并注明施工差异。独立黄色块新增实际模拟承托，避免只改材质。

通过：第七关完整通关、提前搬A、B过推、漏接灰石、低位承托、上廊早暂停等五类失败分支；黄块承托随位置更新；完成撤回与重开。后五关完整回归 LEARNING_REVISION_TWO_PASSED。未修改第八、十关场景。日志：ValidationLogs/Learning07-ConflictPlay.log、Learning07-NextFiveRegression.log。当前验证不等于已证明所有替代解或真人难度达标。

最终补充：前五关 LEARNING_FIVE_PASSED，01—10已分别回归。临时副本实际渲染并检查初态画面，落物、两黄块、承托操作区与出口均在画面内；预览：Design/Learning15/Level07-Conflict-Start.png。源文件完整性 UNITY_SYNC_OK，git diff --check通过。未提交或推送。

## 第八关：借路改路（已施工）

Learning08 已替换旧镜像挡柱题，一条蓝黄翻花连接近岸、岛上工作区与出口；无箱子、压板或动作次数锁。实际参考路线见 LEVEL08_BORROW_ROUTE.md。关键验证：短纸可登岛但所有可达工作位均够不到活动端；近岸拉伸受无支撑位置限制；高位拉伸受低顶阻挡；拉长蓝带切断三维返岛路线；保留入口凸起时末端抬升超预算且不改变纸形/历史，返岛拉平可释放两格并恢复通关。原角色跳高/速度及材料规则保留，仅增加长度拒绝反馈。

独立验证 LEARNING_EIGHT_PASSED，后五关回归 LEARNING_REVISION_TWO_PASSED。日志：ValidationLogs/Learning08-Rework.log、Learning08-NextFiveRegression.log。第七关场景未写入；施工入口 BuildLearningEightRework.Build，验收入口 ValidateLearningNextFive.RunEight。

前五关回归 LEARNING_FIVE_PASSED，01—10已分别验证。新增超预算信息不改变纸体合法形变的判定结果。初态镜头已根据实际渲染缩紧到6.5正交尺寸、焦点(4,5)，展示近岸、岛上工作区和出口；第七关场景SHA-1仍为6b5683acf7244491737f7924baaa3691cc3de62b。

## 第九、十关纳入重做

用户反馈两关均需改。新增 LEVEL09_10_REWORK_DIRECTIONS.md：第九关研究“消除危险与保留后续固化材料”的冲突；第十关先研究支撑用途交接，不再做加长挡柱折返。两关尚未替换，需先验证第九关反应依赖；第七、八关保留。

## 第九关详细设计与前提检查

新增LEVEL09_KEEP_THE_RED.md，细化局部保红、错列承托与提前撤走承托的候选冲突。独立Unity探针确认当前红刺会在蓝色零位移时碎裂（0→4格），因此承托蓝色保红的设计前提不成立。日志Learning09-RedSupportProbe.log。尚未修改材料规则或替换第九关场景，不能记作第九关已完成。

## 第九关：先别消掉它（施工与独立验证完成）

失托判定已修正为原配蓝色真正离开或丢失才使红段碎裂。新灰盒使用真实红蓝翻花、黄色承托块和独立上方蓝源，局部保红后成石。完整参考路线、全部清红失败、错列承托、提前撤托、反应撤回、暂停与重开通过，LEARNING_NINE_PASSED；材料专项FANHUA_MECHANISM_LAB_PASSED。反应后黄块搬运受蓝色占位限制，不按可自由回收设计。当前施工规格见LEVEL09_KEEP_THE_RED.md文末，旧“前提不成立”是修复前记录。

第九关最终验收：前五关LEARNING_FIVE_PASSED、后五关LEARNING_REVISION_TWO_PASSED、翻花专项FANHUA_MECHANISM_LAB_PASSED；初态已实际渲染检查，预览Level09-KeepRed-Start.png。第七、八关场景哈希保持不变。UNITY_SYNC_OK与git diff --check通过。未提交或推送。

## 第十关：交出支撑

第九关难度反馈记录为“适合第四关左右”，暂不调整编号。第十关已制作独立支撑交接灰盒：载体先助登高、后运至终点；同一灰石先作高位中继，支撑变化后的下落又可能堵运输行。两条路线（先运输再续落／错时下落后进一步改形恢复）已实际通关。初态灰石由普通材料反应预结算并保存快照，不设游戏阶段旗标。完整规格LEVEL10_SUPPORT_HANDOFF.md。第七、八、九关场景保持。

第十关后五关完整回归LEARNING_REVISION_TWO_PASSED、前五关LEARNING_FIVE_PASSED。初态无纯三维连接、初始载体运输受纸体阻挡、近侧改形受实体肩部约束、过早续落堵路、继续改形不瞬移灰石、裸最终进路无法登高等分支均通过；两条完整解法、完成撤回和重开通过。日志Learning10-HandoffPlay.log、Learning10-NextFiveRegression.log、Learning10-FirstFiveRegression.log。未提交或推送。

第十关初态已实际渲染检查，预览Level10-Handoff-Start.png；载体、灰石、高跨台和最终出口均在镜头内。已仅写回Learning10场景，第07/08/09场景哈希与施工前一致。最终UNITY_SYNC_OK及git diff --check通过。

## 第十关高台入口修正

根据用户实机反馈，原两格整块高台入口拆成(5,7)低落脚点与X=6、Z=7…8后一级。跳高不变，普通方向跳跃验证通过，两条完整解法重新通过。旧“先竖直跳再向右”的精确回放不再作为此处可玩性的验收依据。

入口修正最终验证：运行时真实顶面高差为灰石到低落脚点0格、低落脚点到上一级1格。两条完整路线及06—10回归通过，已更新Learning10场景及初态预览。日志Learning10-LandingFix.log、Learning10-LandingRegression.log、Learning10-LandingGeometry.log。

## 第十关活动端下方操作平台

用户反馈第4步缺少操作空间，已补X=3…6、Z=2…5的可行走地板。从(6,3)绕到(4,3)，下调后退至(4,2)的支撑与两条通关路线已验证；初态仍没有纯三维步行直达远侧操作区。地板不加入二维实体承托，不改变灰石的两次落点。验证LEARNING_TEN_PASSED，日志Learning10-LowerPlatform.log。

下方平台操作同步修复：反向拉动优先角色正后方的接触纸格，避免等距侧邻截面误选。第十关恢复路线从(4,4)连续下拉到(4,3)/(4,2)，验证末截面正确降低、邻截面3保持不变。平台几何与两种操作侧均保留。

下方平台最终回归：06—10关LEARNING_REVISION_TWO_PASSED，翻花材料／连续纸面专项FANHUA_MECHANISM_LAB_PASSED；新平台下方同列拉动验证通过。Learning10场景与预览已写回，UNITY_SYNC_OK及git diff --check通过。
