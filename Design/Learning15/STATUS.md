# 存档状态 · 翻花核心重做 R2

第6—10关已替换为R2翻花核心灰盒；不再使用独立蓝块或独立红反应格。第1—5关场景保持原样，等待人工反馈；第11—15关未施工。

第06/08/10关按至少5次有效机制操作设计。严格合并连续拉伸／同截面连续推拉后，参考解分别为7/8/8次；水平双排构形分支搜索下界为6/6/8。搜索不是所有颜色反应与连续物理输入的全局最短解证明。

新五关Play模式通关、指定绕解失败分支、撤回和重开检查通过：LEARNING_REVISION_TWO_PASSED。两处机制修复为蓝侧推动分派和蓝色斜接纸体的可进入判定。最终回归结果与日志在本轮完成后附录。

入口不变：Fanhua > Learning 15 > Open Levels 06-10。原庭院与旧关卡不覆盖。

验收说明：NEXT_FIVE_ACCEPTANCE.md；新初态施工图：NextFive-Maps.svg；数据与构形搜索：Revision2/ShapeChallenges.json、Revision2/ConstructionSearch.json；旧交接稿：Revision2/PREVIOUS_ACCEPTANCE.md。

最终回归：前5关 `LEARNING_FIVE_PASSED`，机制实验室 `FANHUA_MECHANISM_LAB_PASSED`。日志分别为 ValidationLogs/LearningRevision2-FirstFive.log、ValidationLogs/LearningRevision2-Mechanisms.log。新关通关日志为 ValidationLogs/LearningRevision2-PlayMode.log。操作计数只存在于策划与验证输出，运行时出口没有读取它。


## 第六关柱体对齐修复

首根上挡柱取消0.75格裁切，恢复整格边界；下挡柱由X=5移至X=6，延长柱底低位纸路。参考解仍为7次机制操作，构形用量8/10。修复版6—10实机验证、受阻不越格、无纸体直达出口检查、撤回和重开全部通过（ValidationLogs/Learning06-GridAlignment.log）。
