using System;
using System.Linq;
using DollShop.Core.Spec;

namespace DollShop.Core
{
    public sealed class StorySequenceRuntime
    {
        private readonly ShiftSession session;
        public StoryDatabase Database { get; }
        private StoryProgress State => session.Progress.story ?? (session.Progress.story=new StoryProgress());
        public StorySceneDef Scene => Database.scenes.FirstOrDefault(s=>s.id==State.activeScene);
        public StoryNodeDef Node => Scene!=null && State.nodeIndex>=0 && State.nodeIndex<Scene.nodes.Length ? Scene.nodes[State.nodeIndex] : null;
        public bool BlocksWork => Scene!=null || Pending()!=null;
        public StorySequenceRuntime(ShiftSession session,StoryDatabase database)
        {
            this.session=session; Database=database;
            foreach(var id in database.flags)if(session.Spec.State.campaign.Get(id)==null)session.Spec.State.campaign.Set(id,false);
        }
        private StorySceneDef Pending() => Database.scenes.FirstOrDefault(s=>s.day==session.Spec.Day && !State.completed.Contains(s.id) && Matches(s));
        private bool Matches(StorySceneDef s)
        {
            switch(s.trigger) {
                case "Intro": return session.Progress.phase==CampaignDayPhase.Intro;
                case "Orientation": return session.Progress.phase==CampaignDayPhase.Working && !session.HasWork;
                case "Outro": return session.Progress.phase==CampaignDayPhase.Outro;
                case "NightRecord": return session.Progress.phase==CampaignDayPhase.NightRecord;
                case "Placed": return State.placedOrder==s.orderId;
                case "Rejected": return State.rejectedOrder==s.orderId;
                default: return session.Progress.phase==CampaignDayPhase.Working && session.Current?.Id==s.orderId && session.Phase.ToString()==s.trigger;
            }
        }
        public bool Refresh()
        {
            if(Scene==null) { var pending=Pending(); if(pending==null)return false; State.activeScene=pending.id; State.nodeIndex=0; State.enteredNode=""; }
            while(Node!=null) {
                var node=Node;
                if(!string.IsNullOrEmpty(node.condition) && !RuleResolution.Test(node.condition,session.Spec.Context())) { State.nodeIndex++; State.enteredNode=""; continue; }
                string key=Scene.id+":"+node.id;
                if(State.enteredNode!=key) {
                    State.enteredNode=key; State.occurrence++;
                    State.incidentOrder=Scene.trigger=="Placed"?State.placedOrder:Scene.trigger=="Rejected"?State.rejectedOrder:session.Current?.Id??0;
                    Apply(node.enter); foreach(var id in node.evidence)AddEvidence(id);
                    if(node.ruleIds.Length>0)session.Spec.BeginIncident(new RuleIncident { day=session.Spec.Day,orderId=State.incidentOrder,
                        kind=node.incidentKind??key,sequence=State.occurrence,ruleIds=node.ruleIds });
                }
                session.Progress.scenePosition=key; return true;
            }
            Complete(); return Refresh();
        }
        public bool Advance()
        {
            if(session.Paused || Node==null || Node.choices.Length>0)return false;
            Move(null); return true;
        }
        public bool Choose(int index)
        {
            if(session.Paused || Node==null || index<0 || index>=Node.choices.Length)return false;
            var choice=Node.choices[index];
            if(!string.IsNullOrEmpty(choice.action))session.Spec.Tick(choice.action);
            Apply(choice.sets); foreach(var id in choice.evidence)AddEvidence(id);
            Move(choice.next); return true;
        }
        private void Move(string next)
        {
            Apply(Node.exit); session.Spec.State.incident=null;
            State.nodeIndex=string.IsNullOrEmpty(next)?State.nodeIndex+1:Array.FindIndex(Scene.nodes,n=>n.id==next);
            State.enteredNode=""; Refresh(); session.NotifyStoryChanged();
        }
        private void Complete()
        {
            var scene=Scene; if(scene==null)return;
            State.completed.Add(scene.id); State.activeScene=""; State.enteredNode=""; State.nodeIndex=0; session.Progress.scenePosition="";
            switch(scene.complete) {
                case "ARRIVAL": session.FinishArrival(); break;
                case "ORIENTATION": session.Spec.Tick("FINISH_ORIENTATION"); session.CompleteAuthoredDay(); break;
                case "OUTRO": session.FinishOutro(); break;
                case "NIGHT": session.FinishNightRecord(); session.SettleCampaignMoney(); break;
            }
        }
        private void Apply(StorySet[] sets) { foreach(var item in sets)session.Spec.State.campaign.Set(item.id,item.value); }
        public void ApplyEvent(string id)
        {
            var effect=Database.eventEffects.FirstOrDefault(e=>e.id==id); if(effect==null)return;
            string key=(session.Spec.State.incident?.Key??State.enteredNode)+":"+id;
            if(State.effects.Contains(key))return; State.effects.Add(key); Apply(effect.sets);
            foreach(var record in effect.evidence)AddEvidence(record);
        }
        public void AddEvidence(string id,int order=0)
        {
            var def=Database.evidence.FirstOrDefault(e=>e.id==id); if(def==null)throw new ArgumentException("Unknown evidence "+id);
            if(order==0)order=State.incidentOrder!=0?State.incidentOrder:session.Current?.Id??0;
            if(!GameState.Persistent.StoryEvidenceGallery.Contains(id))GameState.Persistent.StoryEvidenceGallery.Add(id);
            string key=session.Spec.Day+":"+order+":"+id; if(session.Spec.State.campaign.evidenceRecords.Any(r=>r.id==key))return;
            session.Spec.State.campaign.evidenceRecords.Add(new StoryEvidence { id=key,sourceId=id,title=def.title,text=def.text,artId=def.artId,view=def.view,
                day=session.Spec.Day,orderId=order,minute=session.SpecMinute });
        }
        public void Placed(int order) { State.placedOrder=order; }
        public void Rejected(int order) { State.rejectedOrder=order; AddEvidence("REJECTION_RECEIPT",order); if(session.Current?.Template.id=="DOLL_BUNNY")AddEvidence("LABEL_RECEIPT",order); }
        public bool Recapture(int order)
        {
            if(session.Paused || session.Current?.Id!=order || session.Phase!=ShiftPhase.ReadyToPlace)return false;
            session.Spec.State.campaign.Set("FLAG_AFTER_PHOTO",true);AddEvidence("PHOTO_AFTER",order);session.NotifyStoryChanged();return true;
        }
    }
    public sealed partial class ShiftSession
    {
        private StorySequenceRuntime storyRuntime;
        public StorySequenceRuntime Story => !config.openingStory || Spec==null?null:storyRuntime??(storyRuntime=new StorySequenceRuntime(this,StoryDatabase.Load()));
        public bool StoryBlocksWork => Story?.BlocksWork==true;
        public bool MandatoryOrder => Current?.Template.mandatory==true;
        internal void NotifyStoryChanged() { OnChanged?.Invoke(); }
    }
}
