using System;
using System.Collections.Generic;
using System.Linq;
using DollShop.Core.Spec;
using UnityEngine;

namespace DollShop.Core
{
    [Serializable] public sealed class StorySet { public string id, value; }
    [Serializable] public sealed class StoryChoiceDef
    { public string text, action, next; public StorySet[] sets=Array.Empty<StorySet>(); public string[] evidence=Array.Empty<string>(); }
    [Serializable] public sealed class StoryNodeDef
    {
        public string id, speaker, text, artId, condition, incidentKind;
        public StorySet[] enter=Array.Empty<StorySet>(), exit=Array.Empty<StorySet>();
        public string[] ruleIds=Array.Empty<string>(), evidence=Array.Empty<string>();
        public StoryChoiceDef[] choices=Array.Empty<StoryChoiceDef>();
    }
    [Serializable] public sealed class StorySceneDef
    {
        public string id, trigger, complete;
        public int day, orderId;
        public StoryNodeDef[] nodes=Array.Empty<StoryNodeDef>();
    }
    [Serializable] public sealed class StoryEvidenceDef { public string id, title, text, artId, view; }
    [Serializable] public sealed class StoryEventEffect { public string id; public StorySet[] sets=Array.Empty<StorySet>(); public string[] evidence=Array.Empty<string>(); }
    [Serializable] public sealed class StoryDaySetup { public int day; public string firstDoll, firstNote, firstStory; public string[] firstSteps; public RepairAction[] firstActions; public bool mandatoryFirst; }
    [Serializable] public sealed class StoryDatabase
    {
        public string recordMeta, recaptureText, photoBeforeText, photoAfterText, photoRecorded, photoMissing, photoRecovered;
        public string nextText, recordsText, recordsClose, emptyRecords, recordHeading, photoHeading;
        public StoryDaySetup[] days=Array.Empty<StoryDaySetup>();
        public string[] flags=Array.Empty<string>();
        public StorySceneDef[] scenes=Array.Empty<StorySceneDef>();
        public StoryEvidenceDef[] evidence=Array.Empty<StoryEvidenceDef>();
        public StoryEventEffect[] eventEffects=Array.Empty<StoryEventEffect>();
        // TBD: game_spec 4.4장 — alternate-record review cost is not authored yet; zero is an explicit placeholder.
        public float recordReviewMinutes;
        public static StoryDatabase Load() => JsonUtility.FromJson<StoryDatabase>(Resources.Load<TextAsset>("Story/OpeningStory").text);
        public void Configure(ShiftConfig config, GameSpecDatabase spec)
        {
            var day=Array.Find(days,d=>d.day==config.specDay); if(!config.campaignMode || day==null)return;
            config.openingStory=true; config.abnormalChance=0; // Only authored opening incidents; no random story substitutes.
            if(!string.IsNullOrEmpty(day.firstDoll)) {
                var doll=spec.Doll(day.firstDoll); if(doll==null)throw new ArgumentException("Missing opening doll: "+day.firstDoll);
                var source=Array.Find(config.templates,t=>t.id==doll.id || t.variant==doll.variant) ?? config.templates[0];
                var first=GameSpecAdapter.ApplyDoll(source,doll); first.mandatory=day.mandatoryFirst;
                first.note=first.suspiciousNote=day.firstNote;first.story=day.firstStory;first.steps=day.firstSteps;first.actions=day.firstActions;
                config.templates=(new[]{first}).Concat(config.templates.Where(t=>t.id!=first.id)).ToArray();
            }
            config.Validate();
        }
        public void Validate(GameSpecDatabase spec)
        {
            if(scenes.Select(s=>s.id).Distinct().Count()!=scenes.Length)throw new ArgumentException("Duplicate story scene ID");
            foreach(var scene in scenes) {
                if(scene.nodes.Length==0 || scene.nodes.Select(n=>n.id).Distinct().Count()!=scene.nodes.Length)throw new ArgumentException("Invalid story nodes: "+scene.id);
                foreach(var node in scene.nodes) {
                    if(!string.IsNullOrEmpty(node.condition) && !ConditionParser.TryParse(node.condition,out _,out _))throw new ArgumentException("Invalid story condition");
                    foreach(var id in node.ruleIds)if(!spec.rules.Any(r=>r.id==id && r.active))throw new ArgumentException("Unknown story rule: "+id);
                    foreach(var choice in node.choices)if(!string.IsNullOrEmpty(choice.next) && !scene.nodes.Any(n=>n.id==choice.next))throw new ArgumentException("Missing story destination");
                }
            }
        }
    }
    [Serializable] public sealed class StoryEvidence
    { public string id, sourceId, title, text, artId, view; public int day, orderId; public float minute; }
    [Serializable] public sealed class StoryProgress
    {
        public string activeScene, enteredNode; public int nodeIndex, occurrence, incidentOrder, placedOrder, rejectedOrder;
        public List<string> completed=new List<string>(), effects=new List<string>();
        public List<StoryEvidence> records=new List<StoryEvidence>();
    }
}
