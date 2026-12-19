using UnityEngine;
using UnityEngine.Rendering;
using Phase = LiftOperator.PenaltyFloorController.Phase;

namespace LiftOperator
{
    public sealed class CabinView : MonoBehaviour
    {
        public OperatorLook eyes;
        public Animation doors, mother, alarm;
        public Transform spawnPoint;
        public GameObject cabinLights, emergencyLights, frost;
        public Volume mask;
        public AudioSource motor, speaker, television, ventilation, rain, siren;
        public AudioClip arrival, latch, step, switchSound, fault, whisper;
        public AudioClip motherVoice, leaveVoice;
        public AudioSource voice;
        public GameObject reserveLight;
        public PassengerView motherView;
        public PassengerView Passenger { get; private set; }

        public void EnterStage(LiftSession game)
        {
            motor.Stop();
            television.Stop();
            if (reserveLight.activeSelf)
            {
                reserveLight.SetActive(false);
                cabinLights.SetActive(true);
                if (game.State == Stage.Riding) speaker.PlayOneShot(switchSound);
            }
            switch (game.State)
            {
                case Stage.Arrival:
                    Clear();
                    eyes.Center();
                    Passenger = Instantiate(game.Guest.Card.prefab, spawnPoint, false);
                    Passenger.Dress(game.Guest.Has(Traits.RedOutfit));
                    if (game.Guest.Has(Traits.WetUmbrella)) rain.Play();
                    speaker.PlayOneShot(arrival, .6f);
                    Doors(true);
                    break;
                case Stage.Boarding:
                    var card = game.Guest.Card;
                    Say(game.Guest.Has(Traits.RedOutfit) && card.redVoice ? card.redVoice : card.greetingVoice, Passenger);
                    Passenger.movement.Play(game.Guest.Has(Traits.FestivalMask) ? "GroupEnter" : "Enter");
                    if (!game.Guest.Has(Traits.Void)) speaker.PlayOneShot(step, .48f);
                    break;
                case Stage.SelectFloor:
                    if (game.Guest.Card.answerVoice && (game.Line == game.Guest.Card.floorAnswer || game.Guest.Has(Traits.TVHead)))
                        Say(game.Guest.Card.answerVoice, Passenger);
                    break;
                case Stage.Protest:
                    Say(game.Guest.Card.protestVoice, Passenger);
                    break;
                case Stage.PowerCut:
                    cabinLights.SetActive(false);
                    reserveLight.SetActive(true);
                    speaker.PlayOneShot(fault, .7f);
                    break;
                case Stage.Closing: Doors(false); break;
                case Stage.Riding:
                    motor.Play();
                    if (game.Ride.ScreenOn) television.Play();
                    break;
                case Stage.TargetFloorReached: speaker.PlayOneShot(arrival); break;
                case Stage.Exit:
                    Doors(true);
                    Passenger.movement.Play(game.Guest.Has(Traits.FestivalMask) ? "GroupExit" :
                        game.Guest.Has(Traits.Bloody) ? "Confront" : "Exit");
                    if (!game.Guest.Has(Traits.Void)) speaker.PlayOneShot(step, .55f);
                    break;
                case Stage.Ventilating: Doors(true); break;
                case Stage.ShiftCheck:
                    Doors(false);
                    rain.Stop();
                    break;
                case Stage.Complete: Clear(); break;
                case Stage.Penalty:
                    Doors(false);
                    Clear();
                    eyes.Center();
                    break;
            }
        }

        public void OnPenalty(Phase phase)
        {
            switch (phase)
            {
                case Phase.Detour:
                    cabinLights.SetActive(false);
                    emergencyLights.SetActive(true);
                    if (SettingsPanel.Flicker) alarm.Play();
                    siren.Play();
                    break;
                case Phase.Mother:
                    Doors(true);
                    mother.gameObject.SetActive(true);
                    mother.Play("Appear");
                    speaker.PlayOneShot(whisper, .18f);
                    siren.Stop();
                    Say(motherVoice, motherView);
                    break;
                case Phase.Return:
                    mother.Play("Leave");
                    Say(leaveVoice, motherView);
                    StartCoroutine(ShutAfterMother());
                    break;
                case Phase.Off:
                case Phase.Lost:
                    voice.Stop();
                    siren.Stop();
                    alarm.Stop();
                    emergencyLights.SetActive(false);
                    cabinLights.SetActive(true);
                    mother.gameObject.SetActive(false);
                    break;
            }
        }

        System.Collections.IEnumerator ShutAfterMother()
        {
            yield return new WaitForSeconds(1.48f);
            if (mother.gameObject.activeSelf) Doors(false);
        }

        void Say(AudioClip clip, PassengerView who)
        {
            if (!clip) return;
            voice.clip = clip;
            voice.Play();
            if (who) who.Speak(voice);
        }

        public void Refresh(LiftSession game)
        {
            mask.weight = game.Mask ? 1 : 0;
            frost.SetActive(game.Rules.Has(Mechanic.Cold) && !game.Frozen && game.Temperature < 15);
            if (game.AC != ventilation.isPlaying)
            {
                if (game.AC) ventilation.Play();
                else ventilation.Stop();
            }
            if (game.State == Stage.Riding && Passenger.screen)
            {
                Passenger.ShowTV(game.Ride);
                if (!game.Ride.ScreenOn && television.isPlaying)
                {
                    television.Stop();
                    speaker.PlayOneShot(switchSound);
                }
            }
        }

        public bool Looking() => !Passenger || eyes.IsLookingAt(Passenger.gazePoint);

        bool isOpen;
        void Doors(bool open)
        {
            if (open == isOpen) return;
            isOpen = open;
            doors.Play(open ? "Open" : "Close");
            speaker.PlayOneShot(latch, .65f);
        }

        void Clear()
        {
            rain.Stop();
            voice.Stop();
            if (Passenger) Destroy(Passenger.gameObject);
            Passenger = null;
        }
    }
}
