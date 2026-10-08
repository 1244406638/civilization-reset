# FD00共同参数与内部时间轴

唯一机器源为fd1-rules-v1.json，tools/codegen/generate_rules.py生成两端RulesGenerated，--check检查漂移。规则版本fd1-baseline-1用于新模块开发，不能覆盖已经运行的局，也不能宣称升级为网络4.1或4.2。旧训练/本地原型暂保留原参数、明确非正式比赛；后续迁移必须逐模块测试。

JSON事件是服务器内部调度标记，不是广播协议。不对客户端广播objective.assign、身份名单或NPC私有状态；后续房间处理后才生成按权限过滤的事件。C#生成表仅供显示与一致性校验，不从客户端提交任何权威结果。

RoundTimeline读取宿主注入的单调毫秒时钟，以构造时刻为正式开局0秒。调用方必须已经完成就绪和版本检查。首次advance产生round.started；同一时刻不重复，跳帧返回所有严格按表排序的到期标记。已生成表数组/项不可由调用方修改。

时间达到300秒优先冻结，只产生一次round.frozen并丢弃尚未处理的时间事件；不在服务器停顿后补算过期攻击、拾取或目标验收。返回tick最高6000、elapsed_ms最高300000、remaining_ms最低0。phase为safety/normal/final/frozen。

这不是完整房间tick：宿主仍需按FD26顺序处理移动/状态/攻击/NPC/死亡/拾取/目标转换；160秒hunt.convert必须在当帧有效击杀之后应用。同一时间表中标记顺序不替代上述同帧处理顺序。未定义的玩法或NPC普通攻击参数不得从此表推断。

非法非有限时间/负开局时间/后退时间抛错且不推进游标；已冻结仍校验宿主时钟。生产宿主应将时钟错误视为房间故障，不转为客户端计时。不接受来自HTTP/WSS载荷的当前时间。


2026-10-08：按FD09追加MatchCollectionSeconds=5、HumanLoadSeconds=20。规则语义与原FD00时间轴不变；由同一JSON源生成双方常量。内部匹配状态契约见match-v1.md。
