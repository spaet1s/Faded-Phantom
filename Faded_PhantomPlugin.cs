using System;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace FadedPhantom;

[BepInPlugin("com.tj.phantom", "Faded Phantom", "1.0.0")]
public class FadedPhantom : BaseUnityPlugin
{
    private const string HARMONY_ID = "com.tj.phantom";
    private const string MOD_NAME = "Faded Phantom";
    internal static ManualLogSource Log;

    private void Awake()
    {
        Log = base.Logger;
        Harmony harmony = new Harmony(HARMONY_ID);
        harmony.PatchAll();
        Log.LogInfo($"{MOD_NAME} has been loaded!");
    }

    [ActionCategory("Custom")]
    public class InstantiateAndMoveWithAngle : FsmStateAction
    {
        [RequiredField]
        public FsmGameObject prefab = null!;
        public FsmGameObject phantom = null!;
        public FsmFloat speed = null!;
        public FsmFloat angle = null!;

        private GameObject instance = null!;

        public override void OnEnter()
        {
            if (prefab.Value == null)
            {
                Finish();
                return;
            }

            instance = GameObject.Instantiate(prefab.Value, new Vector3(), Quaternion.Euler(0, 0, angle.value * prefab.Value.transform.localScale.x));
            instance.transform.position = phantom.Value.transform.position;

            var sx = (float)Math.Sin((90f - angle.Value) * (Math.PI / 180)) * speed.Value * instance.transform.localScale.x;
            var sy = (float)Math.Cos((90f - angle.Value) * (Math.PI / 180)) * speed.Value;

            instance.GetComponent<Rigidbody2D>().linearVelocity = new Vector2(-sx, -sy);

            instance.SetActive(true);

            Finish();
            return;

        }

        public override void OnExit()
        {
            if (instance != null)
            {
                GameObject.Destroy(instance);
            }
        }
    }


    [HarmonyPatch(typeof(PlayMakerFSM), "Awake")]
    private static class PlayMakerFSMPatch
    {
        private static void Postfix(PlayMakerFSM __instance)
        {
            var owner = __instance?.gameObject; if (owner == null) return;
            if (!owner.name.StartsWith("phantom", StringComparison.OrdinalIgnoreCase)) return;
            if (__instance == null) return;
            if (__instance.FsmName == null) return;
            if (!string.Equals(__instance.FsmName, "Control", StringComparison.OrdinalIgnoreCase)) return;

            owner.GetComponent<HealthManager>().hp = 1800;
            Log.LogInfo(owner.GetComponent<HealthManager>().hp);

            PatchValues(__instance.Fsm, owner);
            AddActions(__instance.Fsm, owner);
            throwExplosion(__instance.Fsm, owner);
            extraPin(__instance.Fsm, owner);
            rageSpam(__instance.Fsm, owner);
        }

        private static void PatchValues(Fsm fsm, GameObject owner)
        {
            var finishedEvent = FsmEvent.Finished;

            var state = fsm.GetState("Range Check");
            if (state == null)
            {
                Log.LogWarning("State Range Check couldn't be found.");
                return;
            }
            var performanceRegionAction = state.Actions.OfType<CheckHeroPerformanceRegion>().FirstOrDefault();
            performanceRegionAction.MinReactDelay = 0f;
            performanceRegionAction.MaxReactDelay = 0.1f;
            Log.LogInfo("Phantom Range Check delay set to 0-0.1s");

            state = fsm.GetState("G Throw");
            if (state == null)
            {
                Log.LogWarning("State G Throw couldn't be found.");
                return;
            }
            var setVelocityScaleAction = state.Actions.OfType<SetVelocityByScale>().FirstOrDefault();
            setVelocityScaleAction.speed = -70f;
            Log.LogInfo("Phantom G pin speed set to 90f");

            state = fsm.GetState("G Pull Wait");
            if (state == null)
            {
                Log.LogWarning("State G Pull Wait couldn't be found.");
                return;
            }
            var waitAction = state.Actions.OfType<Wait>().FirstOrDefault();
            waitAction.time = 0.1f;
            Log.LogInfo("Phantom G pull wait time set to 0.1s");

            state = fsm.GetState("A Throw");
            if (state == null)
            {
                Log.LogWarning("State A Throw couldn't be found.");
                return;
            }
            var setVelocityAngleAction = state.Actions.OfType<SetVelocityAsAngle>().FirstOrDefault();
            setVelocityAngleAction.speed = 90f;
            Log.LogInfo("Phantom A pin speed set to 70f");

            state = fsm.GetState("A Pull Wait");
            if (state == null)
            {
                Log.LogWarning("State G Pull Wait couldn't be found.");
                return;
            }
            waitAction = state.Actions.OfType<Wait>().FirstOrDefault();
            waitAction.time = 0.1f;
            Log.LogInfo("Phantom A pull wait time set to 0.1s");

            state = fsm.GetState("Parry Block");
            if (state == null)
            {
                Log.LogWarning("State Parry Block couldn't be found.");
                return;
            }
            var faceObjectAction = state.Actions.OfType<FaceObjectV2>().FirstOrDefault();
            faceObjectAction.pauseBetweenTurns = 0.1f;
            Log.LogInfo("Phantom A pull wait time set to 0.1s");

            state = fsm.GetState("Run To");
            if (state == null)
            {
                Log.LogWarning("State Run To couldn't be found.");
                return;
            }
            waitAction = state.Actions.OfType<Wait>().FirstOrDefault();
            waitAction.time = 0.4f;
            Log.LogInfo("Phantom Run time set to 0.4s");
            setVelocityScaleAction = state.Actions.OfType<SetVelocityByScale>().FirstOrDefault();
            setVelocityScaleAction.speed = -20f;
            Log.LogInfo("Phantom Run speed set to 20f");

            state = fsm.GetState("Land");
            if (state == null)
            {
                Log.LogWarning("State Land couldn't be found.");
                return;
            }
            var setGravityAction = state.Actions.OfType<SetGravity2dScale>().FirstOrDefault();
            setGravityAction.gravityScale = 4f;
            Log.LogInfo("Phantom gravity set to 4f");
            //change


            state = fsm.GetState("Jump");
            if (state == null)
            {
                Log.LogWarning("State Jump couldn't be found.");
                return;
            }
            var randomFloatAction = state.Actions.OfType<RandomFloat>().FirstOrDefault();
            randomFloatAction.min = 60f;
            Log.LogInfo("Phantom min jump set to 40f");
            randomFloatAction.max = 60f;
            Log.LogInfo("Phantom max jump set to 60f");

            state = fsm.GetState("A Thunk");
            if (state == null)
            {
                Log.LogWarning("State A Thunk couldn't be found.");
                return;
            }
            waitAction = state.Actions.OfType<Wait>().FirstOrDefault();
            waitAction.time = 0.15f;

            state = fsm.GetState("Stab Antic");
            if (state == null)
            {
                Log.LogWarning("State Stab Antic couldn't be found.");
                return;
            }
            faceObjectAction = state.Actions.OfType<FaceObjectV2>().FirstOrDefault();
            faceObjectAction.pauseBetweenTurns = 0f;
            Log.LogInfo("Phantom Stab Antic face delay set to 0s");

            for (int i = 1; i < 6; i += 2)
            {
                state = fsm.GetState($"Stab {i}");
                if (state == null)
                {
                    Log.LogWarning($"State Stab {i} couldn't be found.");
                    return;
                }
                setVelocityScaleAction = state.Actions.OfType<SetVelocityByScale>().FirstOrDefault();
                setVelocityScaleAction.speed = -90f;
                Log.LogInfo($"Phantom Stab {i} speed set to 90f");
            }

            state = fsm.GetState("Phase?");
            if (state == null)
            {
                Log.LogWarning("State Phase? couldn't be found.");
                return;
            }
            var boolTestAction = state.Actions.OfType<BoolTest>().FirstOrDefault(a => a.isFalse == finishedEvent);
            var phaseActions = state.Actions.ToList();
            phaseActions.Remove(boolTestAction);
            state.Actions = phaseActions.ToArray();


            var hitStab1 = fsm.variables.FindFsmGameObject("Hit Stab 1").Value;
            hitStab1.GetComponent<DamageHero>().damageDealt = 2;

            var hitStab2 = fsm.variables.FindFsmGameObject("Hit Stab 2").Value;
            hitStab2.GetComponent<DamageHero>().damageDealt = 2;

            var pinProj = fsm.variables.FindFsmGameObject("Pin Projectile").Value;
            pinProj.GetComponent<DamageHero>().damageDealt = 2;
        }

        private static void AddActions(Fsm fsm, GameObject owner)
        {
            // dragoon jump state
            var dragoonJumpState = new FsmState(fsm) { Name = "Jump Dragoon" };
            fsm.States = fsm.States.Append(dragoonJumpState).ToArray();
            var finishedEvent = FsmEvent.Finished;

            var setFloatAction = new SetFloatValue
            {
                floatVariable = 0.75f,
                floatValue = 0.6f,
                everyFrame = false,
            };

            dragoonJumpState.Actions = new FsmStateAction[] { setFloatAction };
            Log.LogInfo("Jump dragoon actions set");

            var dragoonAntic = fsm.GetState("Dragoon Antic");

            var DragoonJumpToDragoon = new FsmTransition
            {
                FsmEvent = finishedEvent,
                ToState = dragoonAntic.Name,
                ToFsmState = dragoonAntic
            };

            dragoonJumpState.Transitions = new FsmTransition[] { DragoonJumpToDragoon };
            Log.LogInfo("Jump dragoon transitions set");


            // changing parry to go to normal dragoon
            var InAir = fsm.GetState("In Air");
            var ParryAntic = fsm.GetState("Parry Antic");
            var InAirtoDragoon = InAir.transitions.FirstOrDefault(t => t.ToFsmState == ParryAntic);
            InAirtoDragoon.ToState = dragoonJumpState.Name;
            InAirtoDragoon.ToFsmState = dragoonJumpState;
            Log.LogInfo("Patched In Air to Dragoon from Parry Antic");

            var GetPositionAction = dragoonAntic.actions.OfType<GetPosition>().FirstOrDefault(a => a.y.Name == "Dragoon Y");
            GetPositionAction.y = 0f;
            Log.LogInfo("Patched Dragoon Antic Get Position Y to 0");

            // move parry swipe up
            var ParrySwipe = fsm.GetState("Parry Swipe");
            var SetVelocityByScaleAction = new SetVelocityByScale
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.UseOwner },
                speed = 0f,
                ySpeed = 15f,
                everyFrame = false
            };

            ParrySwipe.Actions = ParrySwipe.Actions.Append(SetVelocityByScaleAction).ToArray();
            Log.LogInfo("Added upward velocity to Parry Swipe");

            var waitAction = ParrySwipe.Actions.OfType<Wait>().FirstOrDefault();
            waitAction.time = 0.5f;

            var fRange = fsm.GetState("Far Range");
            var sendRandomEvent = fRange.Actions.OfType<SendRandomEventV4>().FirstOrDefault(a => a.events.Length == 4);
            sendRandomEvent.events = new FsmEvent[] { FsmEvent.GetFsmEvent("RUN TO"), FsmEvent.GetFsmEvent("G THROW"), FsmEvent.GetFsmEvent("A THROW") };
            sendRandomEvent.weights = new FsmFloat[] { new FsmFloat { Value = 1f }, new FsmFloat { Value = 3f }, new FsmFloat { Value = 2f } };
            sendRandomEvent.eventMax = new FsmInt[] { new FsmInt { Value = 1 }, new FsmInt { Value = 2 }, new FsmInt { Value = 2 } };
            sendRandomEvent.missedMax = new FsmInt[] { new FsmInt { Value = 8 }, new FsmInt { Value = 4 }, new FsmInt { Value = 4 } };

            var dragoonEnd = fsm.GetState("Dragoon End");
            dragoonEnd.Actions = null;
        }

        private static void throwExplosion(Fsm fsm, GameObject owner)
        {
            //im too lazy to optimize this at this point oh well it works it works
            var vessel = new FsmState(fsm) { Name = "Vessel" };
            vessel.CopyActionData(fsm.GetState("Pos"));

            var getPos = vessel.Actions.OfType<GetPosition>().FirstOrDefault();

            var setPos = vessel.Actions.OfType<SetPosition2D>().FirstOrDefault();
            setPos.Y = 104f;

            vessel.Actions = null;
            vessel.CopyActionData(fsm.GetState("Pos"));
            var setPos2 = vessel.Actions.OfType<SetPosition2D>().FirstOrDefault();
            setPos2.Y = 104f;

            vessel.Actions = null;
            vessel.CopyActionData(fsm.GetState("Pos"));
            var setPos3 = vessel.Actions.OfType<SetPosition2D>().FirstOrDefault();
            setPos3.Y = 104f;

            vessel.Actions = null;
            vessel.CopyActionData(fsm.GetState("Pos"));
            var setPos4 = vessel.Actions.OfType<SetPosition2D>().FirstOrDefault();
            setPos4.Y = 104f;

            Log.LogInfo("wassup gng");


            //init
            var finishedEvent = FsmEvent.Finished;
            var throwFocus = new FsmState(fsm) { Name = "Dragoon Throw Pos" };
            fsm.States = fsm.States.Append(throwFocus).ToArray();
            var posState = fsm.GetState("Pos");
            var dragoonFocus = fsm.variables.FindFsmGameObject("Dragoon Focus").Value;
            var pinProj = fsm.variables.FindFsmGameObject("Pin Projectile").Value;
            var throwX = fsm.variables.FindFsmFloat("Dragoon X");
            var thunked = new FsmBool(false);

            Log.LogInfo("Initialized");


            //create transitions
            var aThrow = fsm.GetState("A Throw");
            var thunk = fsm.GetState("A Thunk");
            var aThrowtoDragoon = aThrow.transitions.FirstOrDefault(t => t.ToFsmState == thunk);
            aThrowtoDragoon.ToState = throwFocus.Name;
            aThrowtoDragoon.ToFsmState = throwFocus;
            Log.LogInfo("Patched A Throw to Dragoon Pos from Thunk");

            var dragoonPosToThunk = new FsmTransition
            {
                FsmEvent = finishedEvent,
                ToState = thunk.Name,
                ToFsmState = thunk
            };
            throwFocus.Transitions = new FsmTransition[] { dragoonPosToThunk };

            Log.LogInfo("Created Transitions");


            //copy from drop antic
            var dropState = fsm.GetState("Drop Antic");
            throwFocus.CopyActionData(dropState);
            throwFocus.Actions = throwFocus.Actions.Where(a => a is not Wait).ToArray();

            // add more states
            getPos.gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = pinProj };
            throwFocus.Actions = throwFocus.Actions.Append(getPos).ToArray();

            var setParentNull = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonFocus },
                parent = new FsmGameObject { Value = null },
                resetLocalPosition = true,
                resetLocalRotation = true,
            };
            throwFocus.Actions = throwFocus.Actions.Append(setParentNull).ToArray();

            setPos.GameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonFocus };
            throwFocus.Actions = throwFocus.Actions.Append(setPos).ToArray();

            var setBoolT = new SetBoolValue
            {
                boolVariable = thunked,
                boolValue = true,
                everyFrame = false,
            };
            throwFocus.Actions = throwFocus.Actions.Append(setBoolT).ToArray();

            foreach (var action in throwFocus.Actions)
            {
                Log.LogInfo(action.GetType().Name);
            }

            //----------------------------------------------------------------------------------------------------------------
            Log.LogInfo("--------------------------------------");

            //pos in dash state
            var dragoonBlast = fsm.variables.FindFsmGameObject("Dragoon Blast").Value;
            var dragoonDown = fsm.variables.FindFsmGameObject("Dragoon Down").Value;
            var dragoonDust = fsm.variables.FindFsmGameObject("Pt Dragoon Dust").Value;
            var dash = fsm.GetState("A Dash");
            var setParentNull2 = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonDown },
                parent = new FsmGameObject { Value = null },
                resetLocalPosition = true,
                resetLocalRotation = true,
            };
            dash.Actions = dash.Actions.Append(setParentNull2).ToArray();

            var setParentNull3 = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonBlast },
                parent = new FsmGameObject { Value = null },
                resetLocalPosition = true,
                resetLocalRotation = true,
            };
            dash.Actions = dash.Actions.Append(setParentNull3).ToArray();

            var setParentNull4 = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonDust },
                parent = new FsmGameObject { Value = null },
                resetLocalPosition = true,
                resetLocalRotation = true,
            };
            dash.Actions = dash.Actions.Append(setParentNull4).ToArray();

            setPos2.GameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonDown };
            setPos3.GameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonBlast };
            setPos4.GameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonDust };
            dash.Actions = dash.Actions.Append(setPos2).ToArray();
            dash.Actions = dash.Actions.Append(setPos3).ToArray();
            dash.Actions = dash.Actions.Append(setPos4).ToArray();

            foreach (var action in dash.Actions)
            {
                Log.LogInfo(action.GetType().Name);
            }

            //--------------------------------------------------------------------------------------------
            Log.LogInfo("--------------------------------------");


            var finalCatch2 = fsm.GetState("Final Catch 2");
            var down = fsm.GetState("Dragoon Down");
            finalCatch2.Actions = null;
            finalCatch2.CopyActionData(down);
            finalCatch2.Actions = finalCatch2.Actions.Where(a => a is not Wait).ToArray();

            var removeFocus = fsm.GetState("Remove Focus?").Actions.OfType<ActivateGameObject>().FirstOrDefault();
            finalCatch2.Actions = finalCatch2.Actions.Append(removeFocus).ToArray();

            var boolTest = new BoolTest
            {
                boolVariable = thunked,
                isFalse = finishedEvent,
                everyFrame = false,
            };
            var finalCatchtoList = finalCatch2.Actions.ToList();
            finalCatchtoList.Insert(0, boolTest);
            finalCatch2.Actions = finalCatchtoList.ToArray();

            var blast = fsm.GetState("Dragoon Blast");
            var animation = blast.Actions.OfType<Tk2dPlayAnimationWithEvents>().FirstOrDefault();
            animation.animationCompleteEvent = null;
            finalCatch2.Actions = finalCatch2.Actions.Append(animation).ToArray();
            finalCatch2.Actions = finalCatch2.Actions.Append(blast.Actions.OfType<PlayParticleEmitter>().FirstOrDefault()).ToArray();

            var playVoice = finalCatch2.Actions.OfType<AudioPlayRandomVoiceFromTableV2>().FirstOrDefault();
            var catchToList = finalCatch2.Actions.ToList();
            catchToList.Remove(playVoice);
            finalCatch2.Actions = catchToList.ToArray();

            foreach (var action in finalCatch2.Actions)
            {
                Log.LogInfo(action.GetType().Name);
            }

            //idle
            var setParentPhantom = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonFocus },
                parent = owner,
                resetLocalPosition = true,
                resetLocalRotation = true,
            };
            var idle = fsm.GetState("To Idle");
            idle.Actions = idle.Actions.Append(setParentPhantom).ToArray();

            var setParentPhantom2 = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonBlast },
                parent = owner,
                resetLocalPosition = true,
                resetLocalRotation = true,
            };
            idle.Actions = idle.Actions.Append(setParentPhantom2).ToArray();

            var setParentPhantom3 = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonDown },
                parent = owner,
                resetLocalPosition = true,
                resetLocalRotation = true,
            };
            idle.Actions = idle.Actions.Append(setParentPhantom3).ToArray();

            var setParentPhantom4 = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonDust },
                parent = owner,
                resetLocalPosition = true,
                resetLocalRotation = true,
            };
            idle.Actions = idle.Actions.Append(setParentPhantom4).ToArray();

            var setBoolF = new SetBoolValue
            {
                boolVariable = thunked,
                boolValue = false,
                everyFrame = false,
            };
            idle.Actions = idle.Actions.Append(setBoolF).ToArray();

            dragoonDust.GetComponent<ParticleSystemRenderer>().material.color = new Color(1f, 1f, 1f, 0.4f);
        }

        private static void extraPin(Fsm fsm, GameObject owner)
        {
            //init
            var pinProj = fsm.variables.FindFsmGameObject("Pin Projectile").Value;
            var gThrow = fsm.GetState("G Throw");

            var extraPin = new InstantiateAndMoveWithAngle
            {
                prefab = new FsmGameObject { Value = pinProj },
                phantom = new FsmGameObject { Value = owner },
                speed = new FsmFloat { Value = 70f },
                angle = new FsmFloat { Value = -20f },
            };
            gThrow.Actions = gThrow.Actions.Append(extraPin).ToArray();
            var waitAction = gThrow.Actions.OfType<Wait>().FirstOrDefault();
            waitAction.time = 0.4f;
        }

        private static void rageSpam(Fsm fsm, GameObject owner)
        {
            var vessel = new FsmState(fsm) { Name = "Vesel" };
            vessel.CopyActionData(fsm.GetState("Pos"));

            var getHeroPos = vessel.Actions.OfType<GetPosition>().FirstOrDefault();

            var setPos = vessel.Actions.OfType<SetPosition2D>().FirstOrDefault();
            setPos.Y = 104f;

            vessel.Actions = null;
            vessel.CopyActionData(fsm.GetState("Pos"));
            var setPos2 = vessel.Actions.OfType<SetPosition2D>().FirstOrDefault();
            setPos2.Y = 104f;

            vessel.Actions = null;
            vessel.CopyActionData(fsm.GetState("Pos"));
            var setPos3 = vessel.Actions.OfType<SetPosition2D>().FirstOrDefault();
            setPos3.Y = 104f;

            vessel.Actions = null;
            vessel.CopyActionData(fsm.GetState("Pos"));
            var setPos4 = vessel.Actions.OfType<SetPosition2D>().FirstOrDefault();
            setPos4.Y = 104f;


            //hi wassup
            var finishedEvent = FsmEvent.Finished;
            var focus = new FsmState(fsm) { Name = "Rage Focus" };
            fsm.States = fsm.States.Append(focus).ToArray();
            var dragoonFocus = fsm.variables.GetFsmGameObject("Dragoon Focus").Value;
            var heroXPos = new FsmFloat("Hero X Position");
            fsm.Variables.FloatVariables = fsm.Variables.FloatVariables.Append(heroXPos).ToArray();
            var dragoonX = fsm.variables.GetFsmFloat("Dragoon X");

            //copy from drop antic
            var dropState = fsm.GetState("Drop Antic");
            focus.CopyActionData(dropState);

            // add more states
            var randomPos = new RandomFloat
            {
                min = new FsmFloat { Value = 76.7f },
                max = new FsmFloat { Value = 92.84f },
                storeResult = dragoonX,
            };
            focus.Actions = focus.Actions.Append(randomPos).ToArray();

            getHeroPos.gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = HeroController._instance.gameObject };
            getHeroPos.x = heroXPos;
            focus.Actions = focus.Actions.Append(getHeroPos).ToArray();

            var lerp = new FloatLerp
            {
                StartValue = heroXPos,
                EndValue = dragoonX,
                Time = new FsmFloat { Value = 0.6f },
                StoreValue = dragoonX,
            };

            focus.Actions = focus.Actions.Append(lerp).ToArray();

            var setParentNull = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonFocus },
                parent = new FsmGameObject { Value = null },
                resetLocalPosition = true,
                resetLocalRotation = true,
            };
            focus.Actions = focus.Actions.Append(setParentNull).ToArray();

            setPos.GameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonFocus };
            focus.Actions = focus.Actions.Append(setPos).ToArray();

            var away = fsm.GetState("Dragoon Away");
            var rage = new FsmEvent("Rage");
            fsm.Events = fsm.Events.Append(rage).ToArray();
            var raging = fsm.Variables.GetFsmBool("Raging");

            var awayToRage = new FsmTransition
            {
                FsmEvent = finishedEvent,
                ToState = focus.Name,
                ToFsmState = focus
            };
            away.Transitions = new FsmTransition[] { awayToRage };

            var dragoonBlast = fsm.variables.FindFsmGameObject("Dragoon Blast").Value;
            var dragoonDown = fsm.variables.FindFsmGameObject("Dragoon Down").Value;
            var dragoonDust = fsm.variables.FindFsmGameObject("Pt Dragoon Dust").Value;
            var setParentNull2 = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonDown },
                parent = new FsmGameObject { Value = null },
                resetLocalPosition = true,
                resetLocalRotation = true,
            };
            focus.Actions = focus.Actions.Append(setParentNull2).ToArray();

            var setParentNull3 = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonBlast },
                parent = new FsmGameObject { Value = null },
                resetLocalPosition = true,
                resetLocalRotation = true,
            };
            focus.Actions = focus.Actions.Append(setParentNull3).ToArray();

            var setParentNull4 = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonDust },
                parent = new FsmGameObject { Value = null },
                resetLocalPosition = true,
                resetLocalRotation = true,
            };
            focus.Actions = focus.Actions.Append(setParentNull4).ToArray();

            setPos2.GameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonDown };
            setPos3.GameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonBlast };
            setPos4.GameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonDust };
            focus.Actions = focus.Actions.Append(setPos2).ToArray();
            focus.Actions = focus.Actions.Append(setPos3).ToArray();
            focus.Actions = focus.Actions.Append(setPos4).ToArray();

            var rageJumps = fsm.variables.GetFsmInt("Rage Jumps");
            var countDown = new IntAdd
            {
                intVariable = rageJumps,
                add = new FsmInt { Value = -1 },
                everyFrame = false
            };
            focus.Actions = focus.Actions.Append(countDown).ToArray();

            Log.LogInfo("------------------------------------------------");

            foreach (var action in focus.Actions)
            {
                Log.LogInfo(action.GetType().Name);
            }

            var blast = new FsmState(fsm) { Name = "Rage Blast" };
            fsm.States = fsm.States.Append(blast).ToArray();
            var down = fsm.GetState("Dragoon Down");
            blast.CopyActionData(down);

            var removeFocus = fsm.GetState("Remove Focus?").Actions.OfType<ActivateGameObject>().FirstOrDefault();
            blast.Actions = blast.Actions.Append(removeFocus).ToArray();

            var blastState = fsm.GetState("Dragoon Blast");
            var animation = blastState.Actions.OfType<Tk2dPlayAnimationWithEvents>().FirstOrDefault();
            animation.animationCompleteEvent = null;
            blast.Actions = blast.Actions.Append(animation).ToArray();
            blast.Actions = blast.Actions.Append(blastState.Actions.OfType<PlayParticleEmitter>().FirstOrDefault()).ToArray();

            var waitAction = blast.Actions.OfType<Wait>().FirstOrDefault();
            waitAction.finishEvent = null;

            var debugWait = new Wait
            {
                time = new FsmFloat { Value = 0.3f },
                realTime = false,
                finishEvent = finishedEvent
            };
            blast.Actions = blast.Actions.Append(debugWait).ToArray();

            var activateDown = blast.Actions.OfType<ActivateGameObject>().FirstOrDefault(a => a.gameObject.GameObject.Value == dragoonDown);
            activateDown.gameObject.GameObject = dragoonBlast;

            var intComp = new IntCompare
            {
                integer1 = rageJumps,
                integer2 = 0,
                lessThan = rage
            };
            var focusToList = focus.Actions.ToList();
            focusToList.Insert(0, intComp);
            focus.Actions = focusToList.ToArray();

            var focusToBlast = new FsmTransition
            {
                FsmEvent = finishedEvent,
                ToState = blast.Name,
                ToFsmState = blast
            };


            var blastToFocus = new FsmTransition
            {
                FsmEvent = finishedEvent,
                ToState = focus.Name,
                ToFsmState = focus
            };
            blast.Transitions = new FsmTransition[] { blastToFocus };

            var idle = new FsmState(fsm) { Name = "Reset Rage" };
            fsm.States = fsm.States.Append(idle).ToArray();
            // too lazy to rename ;-;

            var focusToReset = new FsmTransition
            {
                FsmEvent = rage,
                ToState = idle.Name,
                ToFsmState = idle
            };
            focus.Transitions = new FsmTransition[] { focusToBlast, focusToReset };

            var pos = fsm.GetState("Pos");
            var idleToPos = new FsmTransition
            {
                FsmEvent = finishedEvent,
                ToState = pos.Name,
                ToFsmState = pos
            };

            idle.Transitions = new FsmTransition[] { idleToPos };

            var setParentPhantom = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonFocus },
                parent = owner,
                resetLocalPosition = true,
                resetLocalRotation = true,
            };

            idle.Actions = idle.Actions.Append(setParentPhantom).ToArray();

            var setParentPhantom2 = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonBlast },
                parent = owner,
                resetLocalPosition = true,
                resetLocalRotation = true,
            };
            idle.Actions = idle.Actions.Append(setParentPhantom2).ToArray();

            var setParentPhantom3 = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonDown },
                parent = owner,
                resetLocalPosition = true,
                resetLocalRotation = true,
            };
            idle.Actions = idle.Actions.Append(setParentPhantom3).ToArray();

            var setParentPhantom4 = new SetParent
            {
                gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = dragoonDust },
                parent = owner,
                resetLocalPosition = true,
                resetLocalRotation = true,
            };
            idle.Actions = idle.Actions.Append(setParentPhantom4).ToArray();

            var raage = fsm.GetState("Rage?");
            var phaase = fsm.GetState("Phase?");
            var raageTophase = raage.Transitions.FirstOrDefault(a => a.fsmEvent == finishedEvent);
            raageTophase.ToState = phaase.Name;
            raageTophase.ToFsmState = phaase;

            idle.Actions = idle.Actions.Append(new SendEvent { sendEvent = finishedEvent }).ToArray();

            var dRage = fsm.GetState("Dragoon Rage");
            var setInt = dRage.Actions.OfType<SetIntValue>().FirstOrDefault();
            setInt.intValue = 9;
            var setDropTime = dRage.Actions.OfType<SetFloatValue>().FirstOrDefault();
            setDropTime.floatValue = new FsmFloat { Value = 0.7f };

            var setRageTrue = new SetBoolValue
            {
                boolVariable = fsm.Variables.GetFsmBool("Did Rage"),
                boolValue = new FsmBool { Value = true },
                everyFrame = false
            };

            var dRageToList = dRage.Actions.ToList();
            dRageToList.Insert(0, setRageTrue);
            dRage.Actions = dRageToList.ToArray();


            foreach (var action in blast.Actions)
            {
                Log.LogInfo(action.GetType().Name);
            }

            var end = fsm.GetState("Dragoon End");
            var resetInt = new SetIntValue
            {
                intVariable = rageJumps,
                intValue = 1,
                everyFrame = false
            };
            end.Actions = end.Actions.Append(resetInt).ToArray();

            var init = fsm.GetState("Init");
            var resetInt2 = new SetIntValue
            {
                intVariable = rageJumps,
                intValue = 1,
                everyFrame = false
            };
            init.Actions = init.Actions.Append(resetInt2).ToArray();

            var dropTime = new SetFloatValue
            {
                floatVariable = fsm.Variables.GetFsmFloat("Dragoon Drop Time"),
                floatValue = new FsmFloat { Value = 0.8f },
                everyFrame = false
            };
            away.Actions = away.Actions.Append(dropTime).ToArray();
        }
    }
}