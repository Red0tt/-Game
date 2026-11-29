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
