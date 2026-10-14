using System;
using UnityEngine;

namespace CivilizationReset
{
    public static class RoomGameplay
    {
        public const string Version="fd23-boss-bots-development-1";
        [Serializable] public sealed class Context {public string id,kind;}
        public static string Elimination(string reason){switch(reason){case "abandoned":return "主动放弃";case "disconnect_timeout":return "重连宽限超时";case "offline_at_freeze":return "结束时离线";case "boss":return "被终局Boss淘汰";case "patrol":return "被巡逻者淘汰";case "player_attack":return "生命耗尽";default:return "服务器已确认";}}
        [Serializable] public sealed class Self {public float attack_aim_x,attack_aim_y;public string connection_state,elimination_reason;public float reconnect_remaining_ms;public Objective objective;public Hint hunt_hint;public float hunt_warning,idle_warning;public int health,role_epoch,attack_enabled_tick,memory;public HeldItem[] items;public string interaction_kind,interaction_target;public float interaction_remaining_ms;public long action_ack;public bool alive,pending_attack,hide_warning;public string role,hide_state,hide_id;public float cooldown_remaining_ms,stone_remaining_ms,protection_remaining_ms,hide_remaining_ms;public Context context;}
        [Serializable] public sealed class Objective {public string objective_id,type,state,target_actor_id,target_variant_id,target_name,target_appearance;public string[] survey_room_ids,survey_completed_room_ids;public int revision,required_count,current_count,accepted_tick;public bool target_is_bot;}
        [Serializable] public sealed class Hint {public string room;public float expires;}
        [Serializable] public sealed class GoalPoint {public string id,room;public float x,y;public bool completed;}
        [Serializable] public sealed class HeldItem {public string id,kind,variant;}
        [Serializable] public sealed class Node {public string id,room,name;public float x,y;public bool completed,reserved;}
        [Serializable] public sealed class Warning {public int effective_tick;public string rule_id;public string[] closing_hides;public bool closing_soon;}
        [Serializable] public sealed class Visible {public string actor_id;public int health;public bool alive,stone,pending_attack;}
        [Serializable] public sealed class Point {public string id,kind,variant;public int amount;public float x,y,remaining_ms;}
        [Serializable] public sealed class Event {public string type;public long seq;}
        [Serializable] public sealed class Npc {public string id,kind,state,boss_id;public float x,y,aim_x,aim_y,telegraph_remaining_ms,range,angle,width,marker_x,marker_y;}
        [Serializable] public sealed class SpectatorCandidate {public string actor_id;public bool is_bot;}
        [Serializable] public sealed class SpectatorWorld {public BossPhase boss_phase;public Decoration[] decorative_doors;public Visible target;public Visible[] visible;public Point[] items;public Node[] nodes;public Npc[] npcs;public GoalPoint[] submit_points;public int public_progress;public string rule_id;public string[] closed_hides;public bool frozen;}
        [Serializable] public sealed class Spectator {public string target_actor_id;public SpectatorCandidate[] candidates;public RoomMapView.Motion motion;public SpectatorWorld world;}
        [Serializable] public sealed class ScoreBreakdown {public int victory,objective,public_task,memory,trick;}
        [Serializable] public sealed class ResultPreview {public string match_id,actor_id,outcome,digest,proposed_collection_coin_delta;public bool objective_completed;public int score,frozen_tick;public string[] proposed_codex_unlocks;public ScoreBreakdown score_breakdown;}
        public static string Outcome(string outcome){switch(outcome){case "victory":return "胜利条件已达成";case "survived_unqualified":return "未达成胜利条件";case "eliminated":return "已淘汰";case "aborted":return "对局已作废";default:return "等待服务器结果";}}
        [Serializable] public sealed class Decoration {public string id,kind;public float x,y;public bool destroyed;}
        [Serializable] public sealed class BossPhase {public string candidate_id,state;public float scan_warning_ms;}
        [Serializable] public sealed class State {public BossPhase boss_phase;public Decoration[] decorative_doors;public ResultPreview result_preview;public Self self;public GoalPoint[] submit_points,survey_points;public Node[] nodes;public int public_progress;public string rule_id;public Warning warning;public string[] closed_hides;public Visible[] visible;public Point[] footprints,items;public Event[] events;public Npc[] npcs;public bool frozen;}
        public static string ItemName(string kind,string variant){switch(kind){case "relic":return variant=="RV01"?"碎纹玉扣":variant=="RV02"?"青铜齿片":"星纹陶片";case "box":return "目标盲盒";case "story":return "开天石影";default:return kind;}}
        public static string ObjectiveText(Objective o,GoalPoint[] submits=null,int remainingSeconds=-1){if(o==null||string.IsNullOrEmpty(o.type))return "开局第20秒分配个人目标";
            string name=o.type=="O001"?"追猎指定目标":o.type=="O002"?"寻找"+ItemName("relic",o.target_variant_id):o.type=="O003"?"同时持有3个盲盒":"调查房间 "+string.Join("、",o.survey_room_ids??new string[0]);
            return name+" · "+o.current_count+" / "+o.required_count+"\n"+(o.state=="accepted"?"已提交；继续存活到倒计时结束":o.state=="ready"?submits!=null&&submits.Length>0?"去 "+string.Join(" / ",Array.ConvertAll(submits,p=>p.room))+" 房间提交 · 长按3秒":remainingSeconds>=0&&remainingSeconds<=120?"提交点同步中，请等待服务器更新":"待公布提交点：倒计时02:00时":"探索房间，完成个人目标后还需提交");}
        public static string Rule(string id){switch(id){case "R001":return "足迹残留";case "R002":return "视野收缩";case "R003":return "藏身点检修";case "R004":return "记忆追踪（Demo）";default:return "基础规则";}}
        public static string Target(string kind){switch(kind){case "submit":return "提交个人目标（3秒）";case "survey":return "调查目标房间（2秒）";case "public":return "完成公共任务（2秒）";case "hide":return "进入藏匿点";case "health":return "拾取生命包";case "memory":return "拾取记忆（0.5秒）";case "story":return "拾取故事收藏物";default:return "拾取物品";}}
        public static string Result(string code){switch(code){case "OK":return "操作已提交，以服务器结果为准。";case "TARGET_UNAVAILABLE":return "该角色当前不可观战，请切换对象。";case "SPECTATE_NOT_ALLOWED":return "当前不能观战。";case "TARGET_CHANGED":return "目标不可用，请靠近有效目标。";case "ATTACK_COOLDOWN":return "攻击冷却中。";case "ACTOR_BUSY":return "当前状态无法操作。";case "ATTACK_NOT_ALLOWED":return "当前身份尚不能攻击。";case "ELIMINATED":return "已淘汰，不能继续操作。";case "ROUND_FROZEN":return "对局已冻结。";case "STATE_PENDING":return "身份正在切换，请重试。";default:return "操作未生效："+code;}}
        public static string Notice(string kind){switch(kind){case "objective.accepted":return "个人目标已验收；仍需存活至结束。";case "objective.assigned":return "个人目标已分配。";case "objective.updated":return "个人目标进度已更新。";case "public.completed":return "公共任务已完成，本局进度已更新。";case "public.already_completed":return "其他玩家先完成了该节点。";case "combat.hit":return "服务器确认有效攻击命中。";case "actor.eliminated":return "服务器确认玩家淘汰。";case "item.spawned":return "物品掉落已生成。";case "role.changed":return "身份已轮换，请查看当前身份。";default:return null;}}
    }
}
