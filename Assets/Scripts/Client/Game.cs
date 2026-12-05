#pragma warning disable CS0414
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Wolfsun
{
    public sealed partial class Game : MonoBehaviour
    {
        [Serializable] private sealed class DeckSlot
        {
            public string hero;
            public string[] cards;
        }
        [Serializable] private sealed class DailyQuest
        {
            public string id, label;
            public int target, progress;
            public int rewardEmbers;
            public bool claimed;
        }
        [Serializable] private sealed class Profile
        {
            public int progress, campaignBattlesCleared, wins, losses, sealsClaimed, embers, xp;
            public string hero="A23";
            public string[] deck=Campaign.Starter;
            public List<DeckSlot> loadouts=new List<DeckSlot>();
            public bool tutorialDone, skipTutorialOffer;
            public int aiDifficulty=1;
            public string collectionQuery="";
            public string favoriteHero="A23";
            public string cardBack="Foundry/CardBack";
            public string[] unlockedCardBacks=new[]{"Foundry/CardBack"};
            public string dailyStamp="";
            public List<DailyQuest> dailies=new List<DailyQuest>();
            public int ladderAbsolute, ladderStars, starBonus=2, winStreak, peakAbsolute;
            public int seasonYear, seasonMonth, legendPlace, rankedGames, apprenticeLeft=5;
            public double rankedMmr=1500, rankedRd=350, casualMmr=1500, casualRd=350;
            public string[] unlockedAchievements=Array.Empty<string>();
            // Campaign RPG layer (versioned via JsonUtility; migrate from progress on load).
            public string[] completedEncounters=Array.Empty<string>();
            public string[] ownedRelics=Array.Empty<string>();
            public string[] equippedRelics=Array.Empty<string>();
            public List<HeroSkillBuild> skillBuilds=new List<HeroSkillBuild>();
        }
        private enum Page { Home, Story, Collection, Battle, Outcome, Play, Career, Skills }
        private static readonly Color Ink=new Color32(14,23,35,249);
        private static readonly Color Gold=new Color32(242,195,127,255);
        private static readonly Color White=new Color32(245,235,218,255);
        private static readonly Color Muted=new Color32(172,189,197,255);
        private static readonly Color Frost=new Color32(173,221,240,255);
        private readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
        private readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        private Page page;
        private Profile profile;
        private RectTransform stage,root;
        private Font titleFont, bodyFont;
        private AudioSource score, sfx;
        private Match match;
        private readonly HashSet<int> mulligan=new HashSet<int>();
        private List<string> build;
        private readonly HashSet<string> owned=new HashSet<string>();
        private int chapter, collectionPage, filter, cursor=-1, listened, newCards;
        private ActionKind selected=ActionKind.Pass;
        private string inspected, status="", result="", musicName="";
        private bool duel, settings, choosing, ai, presented, ownedOnly, inspectBack, tutorialMatch, queueSearching;
        private string[] rewardCards=Array.Empty<string>();
        private Net.Matchmaker matchmaker=new Net.Matchmaker();
        private Net.QueueMode pendingQueue=Net.QueueMode.Casual;
        private Net.AuthoritativeDuel onlineDuel;
        private string queueStatus="";
        private float queueStarted;
        private readonly List<string> battleLogCache=new List<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if(FindAnyObjectByType<Game>()==null)new GameObject("Dawnwager").AddComponent<Game>();
        }

        private void Awake()
        {
            StartErrorLog();
            QualitySettings.vSyncCount=1;Application.targetFrameRate=-1;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            ImportPreviousWindowsProfile();
#endif
            SetDisplayMode(PlayerPrefs.GetInt(FullscreenPreference,1)!=0);
            if(Camera.main==null)
            {
                var camera=new GameObject("Camera").AddComponent<Camera>();camera.tag="MainCamera";
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Ink;
            }
            if(FindAnyObjectByType<AudioListener>()==null) Camera.main.gameObject.AddComponent<AudioListener>();
            score=gameObject.AddComponent<AudioSource>();score.loop=true;score.spatialBlend=0;
            sfx=gameObject.AddComponent<AudioSource>();sfx.spatialBlend=0;
            reduceMotion=PlayerPrefs.GetInt("wolfsun.reduceMotion",0)!=0;
            turnTimerOn=PlayerPrefs.GetInt("wolfsun.turnTimer",1)!=0;
            confirmPlays=PlayerPrefs.GetInt("wolfsun.confirmPlays",0)!=0;
            shakeOn=PlayerPrefs.GetInt("wolfsun.shake",1)!=0;
            score.volume=PlayerPrefs.GetFloat("wolfsun.music",.62f);
            sfx.volume=PlayerPrefs.GetFloat("wolfsun.effects",.8f);
            profile=LoadProfileSafely();
            profile.progress=Mathf.Clamp(profile.progress,0,Campaign.Chapters.Length);
            if(!UnlockedHero(profile.hero))profile.hero="A23";
            LoadOwned();
            if(!Campaign.LegalDeck(profile.deck,owned))profile.deck=Campaign.Starter;
            profile.loadouts=profile.loadouts??new List<DeckSlot>();
            profile.dailies=profile.dailies??new List<DailyQuest>();
            profile.unlockedAchievements=profile.unlockedAchievements??Array.Empty<string>();
            profile.completedEncounters=profile.completedEncounters??Array.Empty<string>();
            profile.ownedRelics=profile.ownedRelics??Array.Empty<string>();
            profile.equippedRelics=profile.equippedRelics??Array.Empty<string>();
            profile.skillBuilds=profile.skillBuilds??new List<HeroSkillBuild>();
            EnsureCampaignProfile();
            if(profile.starBonus<1)profile.starBonus=2;
            if(profile.rankedMmr<1)profile.rankedMmr=Ladder.DefaultMmr;
            if(profile.casualMmr<1)profile.casualMmr=Ladder.DefaultMmr;
            if(profile.apprenticeLeft<=0&&profile.rankedGames==0&&!profile.tutorialDone)profile.apprenticeLeft=5;
            SyncLadderFromProfile();
            RefreshDailies();
            build=profile.deck.ToList();
            titleFont=Resources.Load<Font>("Display");bodyFont=Resources.Load<Font>("Body");
            if(titleFont==null)titleFont=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if(bodyFont==null)bodyFont=titleFont;
            var canvas=new GameObject("Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            if(FindAnyObjectByType<EventSystem>()==null)
                new GameObject("Event System",typeof(EventSystem),typeof(InputSystemUIInputModule));
            BuildBadgeTextures();
            CreateBackdrop(canvas.transform);
            var o=new GameObject("Stage",typeof(RectTransform));
            stage=o.GetComponent<RectTransform>();stage.SetParent(canvas.transform,false);
            stage.anchorMin=stage.anchorMax=new Vector2(.5f,.5f);stage.sizeDelta=new Vector2(1920,1080);
            Render();
        }

        private bool UnlockedHero(string id)
        {
            return Campaign.HeroUnlocked(id, profile.progress);
        }
        private void LoadOwned()
        {
            owned.Clear();
            foreach(var id in Campaign.Starter)owned.Add(id);
            for(int i=0;i<profile.progress;i++)foreach(var id in Campaign.Rewards(i))owned.Add(id);
            ApplyFounders();
        }
        private void Save()
        {
            string current=PlayerPrefs.GetString("wolfsun.profile","");
            // Keep the previous good save so a corrupted write can be recovered on the next launch.
            if(!string.IsNullOrEmpty(current))PlayerPrefs.SetString("wolfsun.profile.bak",current);
            PlayerPrefs.SetString("wolfsun.profile",JsonUtility.ToJson(profile));PlayerPrefs.Save();
        }
        private static Profile TryParseProfile(string json)
        {
            if(string.IsNullOrWhiteSpace(json))return null;
            try
            {
                var loaded = JsonUtility.FromJson<Profile>(json);
                if (loaded == null) return null;
                loaded.hero = Hero.PlayableId(loaded.hero);
                loaded.favoriteHero = Hero.PlayableId(loaded.favoriteHero);
                loaded.loadouts = loaded.loadouts ?? new List<DeckSlot>();
                loaded.skillBuilds = loaded.skillBuilds ?? new List<HeroSkillBuild>();
                foreach (var loadout in loaded.loadouts) loadout.hero = Hero.PlayableId(loadout.hero);
                foreach (var skillBuild in loaded.skillBuilds) skillBuild.hero = Hero.PlayableId(skillBuild.hero);
                return loaded;
            }
            catch (ArgumentException) { return null; }
        }
        private Profile LoadProfileSafely()
        {
            var loaded=TryParseProfile(PlayerPrefs.GetString("wolfsun.profile",""));
            if(loaded!=null)return loaded;
            var backup=TryParseProfile(PlayerPrefs.GetString("wolfsun.profile.bak",""));
            if(backup!=null){Debug.LogWarning("Dawnwager: save was unreadable, restored the previous backup.");return backup;}
            return new Profile();
        }
        private void StoreDeck()
        {
            var slot=profile.loadouts.FirstOrDefault(d=>d.hero==profile.hero);
            if(slot==null){slot=new DeckSlot{hero=profile.hero};profile.loadouts.Add(slot);}
            slot.cards=profile.deck;
        }
        private void ChooseHero(string id)
        {
            if(!UnlockedHero(id)||profile.hero==id)return;
            StoreDeck();profile.hero=id;
            var saved=profile.loadouts.FirstOrDefault(d=>d.hero==id);
            profile.deck=saved!=null&&Campaign.LegalDeck(saved.cards,owned)?saved.cards:Campaign.Recommend(owned,id);
            build=profile.deck.ToList();Save();status="Deck equipped for "+Hero.Info(id).Name+".";Render();
        }
        // The local player's seat. Offline it is always 0; in an online match the server assigns it.
        private static int mySeat;
        private static int Me => mySeat;
        private static int Foe => 1 - mySeat;

        private void Update()
        {
            TickDuck();
            PollOnline();
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f11Key.wasPressedThisFrame) ToggleFullscreen();
            if (keyboard != null) { BattleKeys(keyboard); FeedbackKeys(keyboard); TourKeys(keyboard); }
            if (presenting && page == Page.Battle && match != null && !ai)
            {
                var pointer = Mouse.current;
                if ((pointer != null && pointer.leftButton.wasPressedThisFrame) || (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)) SkipPresentation();
            }
            if (dragLayer != null) RefreshDrag();
            TickTurnClock();
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame || presenting) return;
            if(dragLayer){CancelDrag();return;}
            if(showAbout){showAbout=false;Render();return;}
            if(showFounders){showFounders=false;Render();return;}
            if(showRules){showRules=false;Render();return;}
            if(settings){settings=false;concedeArmed=false;quitArmed=false;PlayerPrefs.Save();Render();return;}
            if(inspected!=null||choosing){inspected=null;choosing=false;selected=ActionKind.Pass;Render();return;}
            if(page==Page.Home||page==Page.Battle){settings=true;Render();}
            else Go(Page.Home);
        }

        private bool fadeNextRender;
        private bool drawingModal;
        private void Go(Page destination)
        {
            if(destination!=page&&!reduceMotion)fadeNextRender=true;
            if(page==Page.Battle&&destination!=Page.Battle){StopAllCoroutines();ambientOn=false;ambientRunning=false;fuseRunning=false;fuseSparks.Clear();FinishMusicFade();ClearEffects();shaking=false;shakeEnergy=0f;if(stage){stage.anchoredPosition=Vector2.zero;stage.localRotation=Quaternion.identity;}}
            if(destination!=Page.Play&&destination!=Page.Battle)AbortOnlineQueue();
            if(destination==Page.Battle&&!onlineStarting&&online)LeaveOnline();
            if(destination!=Page.Play){queueSearching=false;queueStatus="";}
            if(destination!=Page.Home&&menuAmbience!=null&&menuAmbience.isPlaying)menuAmbience.Stop();
            var previousPage=page;
            ai=false;presenting=false;quitArmed=false;concedeArmed=false;refundArmed=false;showRules=false;showFounders=false;showAbout=false;page=destination;inspected=null;settings=false;status="";
            if(destination!=Page.Battle&&destination!=Page.Outcome){tutorialMatch=false;onlineDuel=null;if(online)LeaveOnline();}
            if(destination!=Page.Battle)ResetPhaseAnnouncements();
            Render();
            if(previousPage!=destination&&!reduceMotion)StartCoroutine(ScreenIn());
        }

        /// <summary>A short fade and rise when a new screen opens.</summary>
        private System.Collections.IEnumerator ScreenIn()
        {
            var target=root;
            if(!target)yield break;
            var group=Ensure<CanvasGroup>(target.gameObject);
            var extras=new System.Collections.Generic.List<CanvasGroup>();
            if(tableLayer)extras.Add(Ensure<CanvasGroup>(tableLayer.gameObject));
            if(hudLayer)extras.Add(Ensure<CanvasGroup>(hudLayer.gameObject));
            foreach(var extra in extras)extra.alpha=0f;
            const float duration=.24f;
            for(float t=0;t<duration&&target;t+=Time.unscaledDeltaTime)
            {
                float k=t/duration,e=1f-(1f-k)*(1f-k)*(1f-k);
                group.alpha=e;
                foreach(var extra in extras)if(extra)extra.alpha=e;
                target.anchoredPosition=new Vector2(0,-16f*(1f-e));
                yield return null;
            }
            if(target){group.alpha=1f;target.anchoredPosition=Vector2.zero;}
            foreach(var extra in extras)if(extra)extra.alpha=1f;
        }
        private readonly System.Collections.Generic.HashSet<string> missingTextures = new System.Collections.Generic.HashSet<string>();
        private Texture2D Texture(string name)
        {
            if (textures.TryGetValue(name, out var tex) && tex != null) return tex;
            // Art that does not exist is remembered, so a board redraw does not hit Resources for it again every time.
            if (missingTextures.Contains(name)) return null;
            tex = Resources.Load<Texture2D>("Art/" + name);
            if (tex == null) missingTextures.Add(name);
            else textures[name] = tex;
            return tex;
        }
        private AudioClip Clip(string name)
        {
            if(!clips.TryGetValue(name,out var clip)){clip=Resources.Load<AudioClip>("Audio/"+name);clips[name]=clip;}
            return clip;
        }
        private void Sound(string cue)
        {
            if(string.IsNullOrEmpty(cue))return;
            var path=cue.Length==3&&char.IsDigit(cue[1])?"Cards/"+cue:cue;
            var clip=Clip(path);if(clip){sfx.PlayOneShot(clip,path.StartsWith("Cards/")?.8f:.65f);if(DuckCues.Contains(cue))DuckMusic(clip.length*.8f+.3f);}
        }
        private AudioSource[] sfxPool;
        private float duckUntil, duckDepth=1f, duckLevel=1f;
        private static readonly HashSet<string> DuckCues=new HashSet<string>{"hero-hit","boss-intro","prophecy-reveal","fimbulwinter","defeat","rank-up","relic-reveal","beacon-claim","match-found"};

        /// <summary>Dips the music under a big stinger or impact and lets it swell back.</summary>
        private void DuckMusic(float seconds,float depth=.45f){duckUntil=Mathf.Max(duckUntil,Time.unscaledTime+seconds);duckDepth=Mathf.Min(duckDepth<1f&&Time.unscaledTime<duckUntil?duckDepth:1f,depth);}
        private void TickDuck()
        {
            bool on=Time.unscaledTime<duckUntil;
            duckLevel=Mathf.MoveTowards(duckLevel,on?duckDepth:1f,Time.unscaledDeltaTime*(on?6f:1.2f));
            if(!on)duckDepth=1f;
            if(score!=null&&musicFade==null)score.volume=PlayerPrefs.GetFloat("wolfsun.music",.62f)*duckLevel;
        }
        private int sfxPoolNext;
        private int hitVariant;

        /// <summary>One-shot with a little pitch and volume variation from a small pool, so repeated impacts never sound identical.</summary>
        private void SoundVaried(string cue, float pitchJitter = .06f, float pitchBias = 0f)
        {
            if(string.IsNullOrEmpty(cue)||sfx==null)return;
            if(cue=="unit-hit"){string[] hits={"unit-hit","unit-hit-2","unit-hit-3"};cue=hits[hitVariant++%hits.Length];}
            var path=cue.Length==3&&char.IsDigit(cue[1])?"Cards/"+cue:cue;
            var clip=Clip(path);if(!clip)return;
            if(sfxPool==null)
            {
                sfxPool=new AudioSource[8];
                for(int i=0;i<sfxPool.Length;i++){sfxPool[i]=gameObject.AddComponent<AudioSource>();sfxPool[i].spatialBlend=0;sfxPool[i].playOnAwake=false;}
            }
            var source=sfxPool[sfxPoolNext++%sfxPool.Length];
            source.pitch=1f+pitchBias+Random.Range(-pitchJitter,pitchJitter);
            source.volume=sfx.volume*(path.StartsWith("Cards/")?.8f:.65f)*Random.Range(.88f,1f);
            source.PlayOneShot(clip);
            if(DuckCues.Contains(cue))DuckMusic(Mathf.Min(1.8f,clip.length*.8f+.3f),.55f);
        }

        private AudioSource score2;
        private Coroutine musicFade;

        /// <summary>Switches the score with a 1.5 s equal-power crossfade instead of cutting.</summary>
        private void Music(string cue)
        {
            if(musicName==cue)return;
            musicName=cue;
            var clip=Clip(cue);
            if(!clip)return;
            if(!score.isPlaying||reduceMotion){score.clip=clip;score.Play();return;}
            if(musicFade!=null)StopCoroutine(musicFade);
            musicFade=StartCoroutine(CrossfadeMusic(clip));
        }

        /// <summary>If a crossfade was cut short by StopAllCoroutines, settle on the incoming track at full volume.</summary>
        private void FinishMusicFade()
        {
            if(musicFade==null||score2==null)return;
            musicFade=null;
            var old=score;score=score2;score2=old;
            old.Stop();old.volume=0f;
            score.volume=PlayerPrefs.GetFloat("wolfsun.music",.62f);
        }

        private IEnumerator CrossfadeMusic(AudioClip clip)
        {
            if(score2==null){score2=gameObject.AddComponent<AudioSource>();score2.loop=true;score2.spatialBlend=0;}
            float target=score.volume>0f?score.volume:PlayerPrefs.GetFloat("wolfsun.music",.6f);
            score2.clip=clip;score2.volume=0f;score2.Play();
            const float duration=1.5f;
            var outgoing=score;
            for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
            {
                float k=t/duration;
                outgoing.volume=target*Mathf.Cos(k*Mathf.PI*.5f);
                score2.volume=target*Mathf.Sin(k*Mathf.PI*.5f);
                yield return null;
            }
            outgoing.Stop();outgoing.volume=0f;
            score2.volume=target;
            score=score2;score2=outgoing;
            musicFade=null;
        }
        // How often and how long the screen is rebuilt; the F9 tour writes this into its report so a Unity run gives real numbers.
        private int renderCount, battleRenderCount, renderRequests;
        private double renderMsTotal, battleRenderMsTotal, renderMsMax;
        private bool renderWanted;

        /// <summary>
        /// Ask for a rebuild at the end of this frame. Several requests in one frame cost one rebuild. Use it from click
        /// handlers that do nothing with the new screen afterwards; code that needs the new pieces at once calls Render().
        /// </summary>
        private void RenderSoon() { renderRequests++; renderWanted = true; }

        private void Render()
        {
            renderWanted = false;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            RenderNow();
            watch.Stop();
            double ms = watch.Elapsed.TotalMilliseconds;
            renderCount++; renderMsTotal += ms; if (ms > renderMsMax) renderMsMax = ms;
            if (page == Page.Battle) { battleRenderCount++; battleRenderMsTotal += ms; }
        }

        private string RenderReport() =>
            "Rebuilds: " + renderCount + " (" + battleRenderCount + " on the battle board), " + renderRequests + " deferred requests, " +
            (renderCount > 0 ? (renderMsTotal / renderCount).ToString("0.0") : "0") + " ms average, " + renderMsMax.ToString("0.0") + " ms worst.";

        private void RenderNow()
        {
            CancelDrag();
            ClearCardPreview();
            viewportShades.Clear();
            tableLayer=null;
            hudLayer=null;
            if(stage)stage.anchoredPosition=Vector2.zero;
            if(root)
            {
                root.gameObject.SetActive(false);
                Destroy(root.gameObject);
            }
            root=Box(stage,"Screen",0,0,1920,1080);
            if(underFx)underFx.SetSiblingIndex(Mathf.Max(0,root.GetSiblingIndex()-1));
            RaiseTopLayers();
            bool openingFade=fadeNextRender;
            if(fadeNextRender){fadeNextRender=false;FadeLayer(root);}
            UpdateBackdrop();
            if(page!=Page.Home&&page!=Page.Battle&&page!=Page.Outcome)Nav();
            switch(page)
            {
                case Page.Home:Home();break;
                case Page.Story:Story();break;
                case Page.Collection:Collection();break;
                case Page.Battle:Battle();break;
                case Page.Outcome:Outcome();break;
                case Page.Play:PlayHub();break;
                case Page.Career:Career();break;
                case Page.Skills:SkillTree();break;
            }
            if(page==Page.Home)TryMenuAmbience();
            Music(page==Page.Battle?(!duel&&!tutorialMatch&&chapter==Campaign.Chapters.Length-1?"Boss":"Battle")
                :page==Page.Story||page==Page.Skills?"Campaign":"Menu");
            DrawModals();
            if(openingFade){FadeLayer(tableLayer);FadeLayer(hudLayer);}
        }

        /// <summary>Menus sit on their own canvas above the battle layers and below toasts.</summary>
        private void DrawModals()
        {
            bool any=inspected!=null||showRules||showFounders||showAbout||settings;
            if(!any)return;
            var screen=root;
            var modal=Box(screen,"Modals",0,0,1920,1080);
            MountCanvas(modal,SortModal,true);
            var previous=drawingModal;
            drawingModal=true;
            root=modal;
            try
            {
                if(inspected!=null)Inspect();
                if(showRules)RulesOverlay();
                if(showFounders)FoundersOverlay();
                if(showAbout)AboutOverlay();
                if(settings)Settings();
            }
            finally{drawingModal=previous;root=screen;}
        }

        private void FadeLayer(RectTransform target)
        {
            if(!target)return;
            var group=Ensure<CanvasGroup>(target.gameObject);
            group.alpha=0f;
            StartCoroutine(FadeIn(group,.22f));
        }
        private RectTransform Box(Transform parent,string name,float x,float y,float w,float h)
        {
            var o=new GameObject(name,typeof(RectTransform));var r=o.GetComponent<RectTransform>();r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);
            r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
        }
        private RawImage Picture(Transform parent,string name,float x,float y,float w,float h,Color? tint=null)
        {
            var view=Box(parent,name,x,y,w,h).gameObject.AddComponent<RawImage>();
            view.texture=Texture(name);view.color=tint??Color.white;view.raycastTarget=false;return view;
        }
        private RawImage Fit(Transform parent,string name,float x,float y,float w,float h)
        {
            var tex=Texture(name);
            if(tex==null)return Picture(parent,name,x,y,w,h,new Color(0,0,0,0));
            float s=Mathf.Min(w/tex.width,h/tex.height);float pw=tex.width*s,ph=tex.height*s;
            return Picture(parent,name,x+(w-pw)*.5f,y+(h-ph)*.5f,pw,ph);
        }
        private RawImage Cover(Transform parent,string name,float x,float y,float w,float h,Color tint)
        {
            var view=Picture(parent,name,x,y,w,h,tint);
            var t=view.texture;if(!t)return view;
            float aspect=w/h, src=(float)t.width/t.height;
            if(src>aspect){float crop=aspect/src;view.uvRect=new Rect((1-crop)/2,0,crop,1);}
            else{float crop=src/aspect;view.uvRect=new Rect(0,(1-crop)/2,1,crop);}
            return view;
        }
        private static Image Fill(RectTransform parent,Color fill,bool hit=false)
        {
            var image=parent.gameObject.AddComponent<Image>();image.color=fill;image.raycastTarget=hit;return image;
        }
        private RectTransform ColorBox(Transform parent,string name,float x,float y,float w,float h,Color fill,bool hit=false)
        {var box=Box(parent,name,x,y,w,h);Fill(box,fill,hit);return box;}
        /// <summary>Body copy never draws under 18px. Health, attack, cost and other in-match numbers never draw under 22px.</summary>
        private const int BodyTextFloor = 18;
        private const int CriticalTextFloor = 22;

        /// <summary>Floor in CanvasScaler reference pixels (the 1920×1080 layout), not screen pixels and not a parent scale.</summary>
        private int TextFloor(Transform parent, bool critical)
        {
            return critical ? CriticalTextFloor : BodyTextFloor;
        }

        private Text Label(Transform parent,string words,float x,float y,float w,float h,int size,Color color,bool formal=false,TextAnchor anchor=TextAnchor.MiddleLeft, bool micro=false, bool critical=false)
        {
            if(!micro)
            {
                int floor=TextFloor(parent, critical);
                if(size<floor)size=floor;
                // A line shorter than the face clips descenders. Grow only that box.
                if(h>0f&&h<size+6f)h=size+6f;
            }
            var o=Box(parent,words,x,y,w,h);
            var t=o.gameObject.AddComponent<Text>();t.font=formal?titleFont:bodyFont;
            t.text=words;t.fontSize=size;t.color=color;t.alignment=anchor;t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
            return t;
        }
        /// <summary>Unity's == null aware GetOrAdd; the ?? operator misses destroyed/missing components in the Editor.</summary>
        private static T Ensure<T>(GameObject go) where T:Component
        {
            var c=go.GetComponent<T>();
            return c?c:go.AddComponent<T>();
        }
        private Button Click(RectTransform rect,Action action,bool enabled=true,Graphic graphic=null)
        {
            // Unity allows only one Graphic on a GameObject. Clickable panels can already have an Image.
            if(!graphic)graphic=rect.GetComponent<Graphic>();
            if(!graphic)graphic=Fill(rect,new Color(0,0,0,.012f),true);
            graphic.raycastTarget=true;
            var b=rect.gameObject.AddComponent<Button>();b.targetGraphic=graphic;b.interactable=enabled;
            if(action!=null)b.onClick.AddListener(()=>action());
            if(graphic is Image image&&image.color.a==0)b.transition=Selectable.Transition.None;
            return b;
        }
        private void Button(string label,float x,float y,float w,float h,Action action,bool enabled=true,bool primary=false,Transform parent=null)
        {
            TableButton(label,x,y,w,h,action,enabled,primary,parent);
        }
        private void Frame(Transform parent,float x,float y,float w,float h,bool ice=false,Color? tint=null)
        {
            ChromePanel(parent,"Panel",x,y,w,h, ice ? "PanelGold" : "Panel");
        }
        private void Rule(float x,float y,float w)=>ColorBox(root,"Section rule",x,y,w,1,Edge);
        private static string Lane(int lane)=>lane==0?"West":"East";
    }
}
