# FD15 目标协议

gameplay_version=fd15-objectives-development-1，ready严格匹配。参数仍以fd1-rules-v1.json生成两端。action.interact复用；目标ID为survey:Qxxx或submit:房间ID，只有服务器计算的合法context才可开始，不接受客户端目标结果。

gameplay.self.objective仅本人：objective_id/type/revision/state/required_count/current_count/target_actor_id/target_variant_id/survey_room_ids/survey_completed_room_ids/accepted_tick。追猎另附target_name/target_appearance/target_is_bot，不含身份或位置。self.hunt_hint仅限时房间、到期时间，self.hunt_warning/self.idle_warning只本人。目标元数据不进入room.seats公开扩展。

gameplay.submit_points仅180秒起公开，两点全图可见；gameplay.survey_points只本人指定调查房间节点，全图可见，不暴露玩家。其他角色目标/背包/AI线索绝不序列化给他人。

objective.assigned/updated/accepted、hunt.target_warning、hunt.room_hint、idle.warning均私人事件。已消耗实物账本改consumed，accepted状态不会因掉落/淘汰回退；它不是胜利结算，最终仍需存活与FD18判定。断线淘汰事件源待FD17接入。
