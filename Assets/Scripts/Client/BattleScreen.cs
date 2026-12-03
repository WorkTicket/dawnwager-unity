using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Wolfsun
{
    public sealed partial class Game
    {
        private void StartMatch(bool practice)
        {
            if(!practice&&!Campaign.CanPlayChapter(chapter,profile.progress))return;
            StopAllCoroutines();
            if(!Campaign.LegalDeck(profile.deck,owned))
            {
                profile.deck=Campaign.Starter;
                Save();
            }
            ResetMatchState();
            returnPage=practice?Page.Play:Page.Story;
            duel=practice;
            tutorialMatch=false;
            campaignChapter=-1;
            if(practice)
            {
                var random=new System.Random();
                var skirmish=Campaign.Skirmishes[random.Next(Campaign.Skirmishes.Length)];
                match=new Match(profile.deck,Catalog.Deck(Catalog.ThemedDecks[skirmish.Deck]),profile.hero,"M23",skirmish.First,skirmish.Second,random.Next(),skirmish.Health);
                status=skirmish.Name;
            }
            else
            {
                var foe=Campaign.Chapters[chapter];
                var enc=CampaignMeta.MainAt(chapter);
                activeEncounterId=enc?.Id??("C0"+(chapter+1));
                activeCampaignBattle=NextCampaignBattle(chapter);
                campaignChapter=chapter;
                bool boss=activeCampaignBattle==Campaign.SkirmishesPerChapter;
                var rules=SnapshotCampaignRules(boss ? activeEncounterId : "");
                match=new Match(profile.deck,Campaign.EnemyDeck(chapter,activeCampaignBattle),profile.hero,foe.Hero,
                    foe.First,foe.Second,Environment.TickCount,Campaign.FoeHealth(chapter,activeCampaignBattle),rules);
                match.Players[1].HeroPowerEnabled=boss;
            }
            Go(Page.Battle);
            DealOpeningHand();
            StartCoroutine(PreloadVfx());
        }

        /// <summary>Loads both decks' effect atlases one per frame during the opening, so no spell hitches on its impact frame.</summary>
        private IEnumerator PreloadVfx()
        {
            if(match==null)yield break;
            var seen=new System.Collections.Generic.HashSet<string>();
            foreach(var player in match.Players)
            {
                // Snapshot before any yield. Keep Hand and draws mutate Hand and Pile.
                var ids=player.Hand.Concat(player.Pile).ToList();
                foreach(var id in ids)
                {
                    if(!seen.Add(id))continue;
                    var entry=VfxFor(id);
                    if(entry==null)continue;
                    if(!string.IsNullOrEmpty(entry.primary)){LoadVfxAtlas(entry.primary);yield return null;}
                    if(!string.IsNullOrEmpty(entry.secondary)){LoadVfxAtlas(entry.secondary);yield return null;}
                }
            }
        }

        private void ResetMatchState()
        {
            activeCampaignBattle=-1;
            activeEncounterId="";
            lastHandCount=0;
            ai=false;showRules=false;rewardCards=Array.Empty<string>();newCards=0;presented=false;listened=0;
            mulligan.Clear();choosing=false;presenting=false;selected=ActionKind.Pass;cursor=-1;inspected=null;status="";
            pendingRelicChoices=Array.Empty<string>();pendingRelicEncounter="";
            PlayerPrefs.SetInt("dawnwager.rated",0);
            ResetPhaseAnnouncements();
            playHistory.Clear(); pendingPlay = null; lastReward = default;
            System.Array.Clear(matchPlays, 0, 2); System.Array.Clear(matchAttacks, 0, 2);
        }

        private void Command(Move move, Vector2? dragOrigin = null)
        {
            endTurnArmed=false;
            if(online){if(!presenting)SendOnlineMove(move,dragOrigin);return;}
            if(presenting || !ResolveWithMotion(Me,move,dragOrigin))return;
            Schedule();
        }
        private float cueDelay;
        private string MixLog()
        {
            var newBeats=match.Log.Skip(listened).Where(b=>!string.IsNullOrEmpty(b.Sound)).ToList();
            listened=match.Log.Count;
            if(newBeats.Count==0)return null;
            // Priority queue so combat/UI cues are not dropped behind a single card VO.
            string[] priority={"prophecy-reveal","beacon-claim","unit-hit","shield-break","pass-turn",
                "card-play-unit","card-play-order","card-play-site","card-deal","card-draw-1"};
            var ordered=new System.Collections.Generic.List<string>();
            foreach(var key in priority)
            {
                var hit=newBeats.FirstOrDefault(b=>b.Sound==key);
                if(hit!=null&&!ordered.Contains(key))ordered.Add(key);
            }
            foreach(var beat in newBeats)
            {
                if(ordered.Contains(beat.Sound))continue;
                // Card VO — play kind foley first, then voice after a short delay in the queue.
                if(beat.Sound.Length==3&&char.IsDigit(beat.Sound[1]))
                {
                    string foley=PlayFoleyForCard(beat.Sound);
                    if(foley!=null&&!ordered.Contains(foley))ordered.Add(foley);
                    ordered.Add(beat.Sound);
                    continue;
                }
                ordered.Add(beat.Sound);
            }
            if(ordered.Count==0)ordered.Add(newBeats[newBeats.Count-1].Sound);
            float wait=cueDelay;cueDelay=0f;
            StartCoroutine(PlayCueQueue(ordered,wait));
            return ordered[0];
        }

        private static string PlayFoleyForCard(string id)
        {
            try
            {
                var card=Catalog.Get(id);
                if(card.Kind==Kind.Unit)return "card-play-unit";
                if(card.Kind==Kind.Order)return "card-play-order";
                if(card.Kind==Kind.Site)return "card-play-site";
            }
            catch { /* ignore unknown */ }
            return null;
        }

        private System.Collections.IEnumerator PlayCueQueue(System.Collections.Generic.List<string> cues,float wait=0f)
        {
            if(wait>0f)yield return new WaitForSecondsRealtime(wait);
            string lastVariation=null;
            int burst=0;
            float burstWindow=Time.unscaledTime;
            for(int i=0;i<cues.Count;i++)
            {
                string cue=cues[i];
                // Limit repeated draw/UI to 3 / 150ms; avoid same variation back-to-back.
                bool isDraw=cue!=null&&(cue.StartsWith("card-draw")||cue=="card-deal"||cue.StartsWith("ui-"));
                if(isDraw)
                {
                    if(Time.unscaledTime-burstWindow>0.15f){burst=0;burstWindow=Time.unscaledTime;}
                    if(burst>=3)continue;
                    burst++;
                }
                if(cue==lastVariation)continue;
                lastVariation=cue;
                SoundVaried(cue);
                float gap=cue!=null&&cue.Length==3&&char.IsDigit(cue[1])?.12f:.07f;
                if(i<cues.Count-1)yield return new WaitForSecondsRealtime(gap);
            }
        }
        private void Schedule()
        {
            if(match.Winner>=0)
            {
                if(!presented){presented=true;StartCoroutine(ShowResult());}
                return;
            }
            if(match.Turn==Foe&&!ai&&!online)StartCoroutine(Enemy());
        }
        // Campaign foes follow a fixed difficulty ramp; practice and quick duels use the player's Opponent Skill setting.
        private int campaignChapter = -1;
        private readonly System.Random aiRoll = new System.Random();
        private IEnumerator Enemy()
        {
            ai=true;
            while(page==Page.Battle&&match.Turn==Foe&&match.Winner<0)
            {
                yield return new WaitForSecondsRealtime(1.0f*Pace);
                while((settings||showRules||presenting)&&page==Page.Battle)yield return null;
                int aiLevel = tutorialMatch ? 0 : campaignChapter >= 0 ? Campaign.AiLevel(campaignChapter, activeCampaignBattle, aiRoll.NextDouble()) : Mathf.Clamp(profile.aiDifficulty, 0, 2);
                var move=match.ChooseAI(Foe, aiLevel);
                bool resolved=move!=null&&ResolveWithMotion(Foe,move);
                if(resolved)yield return new WaitForSecondsRealtime((move.Kind==ActionKind.Play?3.0f:move.Kind==ActionKind.Attack?1.6f:.9f)*Pace);
                if(!resolved)
                {
                    // Never leave the match stuck on the enemy's turn: fall back to passing.
                    if(match.Turn==Foe&&match.Winner<0)match.Apply(Foe,new Move(ActionKind.Pass));
                    break;
                }
            }
            ai=false;
            presenting=false;
            // The last enemy move re-rendered while ai was still set, so redraw now that it is the player's turn.
            if(page==Page.Battle&&match!=null)Render();
            if(match.Winner>=0)Schedule();
        }
        /// <summary>Enemy turns run at one deliberate pace so every action can be read; there is no speed-up setting.</summary>
        private const float Pace = 1f;

        private IEnumerator ShowResult()
        {
            yield return new WaitForSecondsRealtime(.85f);
            while(settings||showRules||presenting)yield return null;
            if(page!=Page.Battle)yield break;
            if(!reduceMotion)
            {
                // Lethal moment: the fallen hero erupts, the screen shakes, and the verdict is named before the outcome screen.
                var layer=CardAnimationLayer();
                bool victory=match.Winner==Me;
                int loser=Foe;
                Color tone=victory?Gold:EnemyCopper;
                if(heroBadges[loser])
                {
                    Vector2 at=CenterAnchored(heroBadges[loser]);
                    StartCoroutine(Burst(layer,at,tone,36,460f));
                    StartCoroutine(RingFx(layer,at,40f,420f,tone,.6f,0f));
                    StartCoroutine(Flash(layer,at,520f,Color.white,.3f));
                }
                shakeEnergy=0f;StartCoroutine(Shake(22f));
                SoundVaried(victory?"beacon-claim":"shield-break",.02f);
                ShowPhaseBanner(layer,victory?"Victory":"Defeat",victory?"The line holds":"The line breaks",tone,1.3f);
                yield return new WaitForSecondsRealtime(1.5f);
                if(page!=Page.Battle)yield break;
            }
            var before=new System.Collections.Generic.HashSet<string>(owned);
            int sealsNow=match.Players[Me].Seals;
            bool won=match.Winner==Me;
            if(won)
            {
                result="Victory";
                if(!duel&&!tutorialMatch&&CanContinueChapter)
                {
                    if (chapter == profile.progress && activeCampaignBattle == NextCampaignBattle(chapter))
                        profile.campaignBattlesCleared++;
                    Save();
                }
                else if(!duel&&!tutorialMatch)
                {
                    bool optionalRun=CampaignMeta.Encounters.Any(e=>e.Id==activeEncounterId&&e.IsOptional);
                    bool firstMainClear=!optionalRun&&chapter==profile.progress;
                    if(firstMainClear)
                    {
                        profile.progress++;profile.campaignBattlesCleared=0;LoadOwned();
                        rewardCards=owned.Except(before).OrderByDescending(x=>Catalog.Get(x).Legendary).ThenBy(x=>x).ToArray();
                        newCards=rewardCards.Length;
                    }
                    string encId=activeEncounterId;
                    if(string.IsNullOrEmpty(encId))
                    {
                        var enc=CampaignMeta.MainAt(chapter);
                        encId=enc?.Id??"";
                    }
                    var cleared=CampaignMeta.Encounters.FirstOrDefault(e=>e.Id==encId);
                    if(!string.IsNullOrEmpty(encId)&&!EncounterCleared(encId))
                        ClaimFirstClear(encId,cleared?.Relic??"");
                    Save();
                }
                Sound("victory");
            }
            else
            {
                result=match.Winner==2?"Draw":"Defeat";
                if(match.Winner!=2)UiSound("defeat");
            }
            RecordMatchEnd(won,duel||tutorialMatch,Mathf.Max(0,sealsNow));
            if(PlayerPrefs.GetInt("dawnwager.rated",0)==1)
            {
                ApplyRatedResult(won,(Net.QueueMode)PlayerPrefs.GetInt("dawnwager.lastMode",0),
                    PlayerPrefs.GetFloat("dawnwager.lastOppMmr",1500),PlayerPrefs.GetFloat("dawnwager.lastOppRd",200));
                PlayerPrefs.SetInt("dawnwager.rated",0);
            }
            onlineDuel=null;
            Go(Page.Outcome);
            // Keep tutorialMatch through Outcome CTAs; cleared when leaving Outcome via Go().
        }
    }
}
