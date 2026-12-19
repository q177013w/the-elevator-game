#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace LiftOperator.Tests
{
    public sealed class SceneTests
    {
        const string SaveKey = "Lift.Shift";
        int original;
        [SetUp]
        public void Setup() => original=PlayerPrefs.GetInt(SaveKey,0);
        [TearDown]
        public void Cleanup()
        {
            if(original == 0) PlayerPrefs.DeleteKey(SaveKey);
            else PlayerPrefs.SetInt(SaveKey,original);
            PlayerPrefs.Save();
            AudioListener.pause=false;
            Time.timeScale=1;
        }

        static void Click(Transform root,string name)
        {
            var button=root.GetComponentsInChildren<Button>().Single(b=>b.name==name);
            Assert.IsTrue(button.isActiveAndEnabled && button.IsInteractable(),name);
            button.onClick.Invoke();
        }

        static void Photo(string name,int width=1280,int height=720)
        {
            var cam=Camera.main;
            var canvas=Object.FindFirstObjectByType<Canvas>();
            var oldMask=cam.cullingMask;
            var rt=RenderTexture.GetTemporary(width,height,24);
            var prior=RenderTexture.active;
            var film=new Texture2D(width,height,TextureFormat.RGB24,false);
            var dir="Library/OperatorChecks";
            Directory.CreateDirectory(dir);
            try
            {
                cam.cullingMask=~0;
                cam.targetTexture=rt;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=cam;
                canvas.planeDistance=.48f;
                canvas.scaleFactor = Mathf.Min(width / 1600f, height / 900f);
                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active=rt;
                film.ReadPixels(new Rect(0,0,width,height),0,0);
                film.Apply();
                File.WriteAllBytes(dir+"/"+name+".png",film.EncodeToPNG());
            }
            finally
            {
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                cam.targetTexture=null;cam.cullingMask=oldMask;
                RenderTexture.active=prior;RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(film);
            }
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator MenuRidePenaltyRestart()
        {
            SceneManager.LoadScene("menu");
            yield return null;
            yield return null;
            var menu=Object.FindFirstObjectByType<MainMenu>();
            Assert.IsNotNull(menu);
            Photo("menu");
            var title = menu.transform.Find("Lobby/Name").GetComponent<Text>();
            Assert.Greater(title.cachedTextGenerator.vertexCount, 12, "Название главного меню");
            Click(menu.transform,"Rules");yield return null;
            Photo("rules");
            for(int i=1;i<=5;i++)
            {
                Click(menu.transform,"Next");
                yield return null;
                Photo("rules"+i);
            }
            Click(menu.transform,"Close");
            Click(menu.transform,"Shift");yield return null;
            Photo("shifts");
            Click(menu.transform,"Shift 0");
            yield return null;yield return null;
            var host=Object.FindFirstObjectByType<ShiftController>();
            Assert.IsNotNull(host);
            var g=host.Game;
            Assert.IsFalse(host.Paused);
            Assert.AreEqual(Stage.Arrival,g.State);
            Assert.IsNotNull(host.cabin.Passenger);
            Assert.IsFalse(Application.CanStreamedLevelBeLoaded("startday1"));
            Assert.IsTrue(menu==null);
            host.debugPanel.SetRate(3);
            yield return new WaitForSeconds(1.48f);
            Assert.AreEqual(Stage.BoardingDecision,g.State);
            Assert.Greater(host.cabin.doors.transform.Find("Right").localPosition.x,1.1f);
            Photo("boarding");
            Click(host.transform,"Admit");
            Assert.AreEqual(g.Guest.Card.greetingVoice,host.cabin.voice.clip);
            yield return new WaitForSeconds(2.17f);
            Assert.AreEqual(Stage.Dialogue,g.State);
            Assert.Less(host.cabin.Passenger.transform.Find("Visitor").localPosition.z,-.5f);
            Photo("dialogue");
            Photo("standard",1024,768);
            Click(host.transform,"Silence");
            Click(host.transform,"Floor 8");
            yield return new WaitForSeconds(1.48f);
            Assert.AreEqual(Stage.Riding,g.State);
            Assert.Less(host.cabin.doors.transform.Find("Right").localPosition.x,.55f);
            yield return new WaitForSeconds(3.55f);
            Assert.AreEqual(Stage.TargetFloorReached,g.State);
            Click(host.transform,"E  Open");
            yield return new WaitForSeconds(3.2f);
            Click(host.transform,"Q  Close");
            Assert.AreEqual(Stage.ShiftCheck,g.State);
            yield return new WaitForSeconds(4);
            Assert.AreEqual(1,g.Stop);
            host.debugPanel.Toggle();
            yield return null;Photo("debug");
            Click(host.transform,"Spawn 4");
            host.debugPanel.Toggle();
            host.debugPanel.SetRate(3);
            yield return new WaitForSeconds(1.35f);
            Click(host.transform,"Admit");yield return new WaitForSeconds(2.1f);
            Photo("bloody");
            Click(host.transform,"Silence");Click(host.transform,"Floor 16");
            yield return new WaitForSeconds(5.1f);
            Assert.AreEqual(Stage.Penalty,g.State);
            yield return new WaitForSeconds(4.65f);
            Assert.AreEqual(PenaltyFloorController.Phase.Mother,g.Penalty.State);
            Assert.AreEqual(host.cabin.motherVoice,host.cabin.voice.clip);
            Photo("mother");
            Click(host.transform,"Answer 2");
            yield return new WaitForSeconds(3.5f);
            Assert.AreEqual(Stage.ShiftCheck,g.State);
            Assert.IsFalse(host.cabin.mother.gameObject.activeSelf);
            yield return new WaitForSeconds(2.8f);
            g.TestPenalty();
            yield return new WaitForSeconds(3.5f);
            Click(host.transform,"Answer 0");
            Assert.AreEqual(Stage.GameOver,g.State);
            Photo("over");
            Click(host.transform,"Advance");
            yield return null;yield return null;
            host=Object.FindFirstObjectByType<ShiftController>();
            Assert.AreEqual(0,host.Game.Log.Total);
            Assert.IsFalse(host.Paused);
            host.debugPanel.SetRate(3);
            foreach(int id in new[]{1,3,7,9,10,8,6})
            {
                host.Game.Force(new Visit(host.manual.passengers[id],id==1));
                yield return new WaitForSeconds(1.49f);
                host.Game.Decide(true);
                yield return new WaitForSeconds(2.05f);
                if(id==3)
                {
                    host.Game.Speak(Reply.Agree);
                    host.Game.ChooseFloor(18);
                    yield return new WaitForSeconds(4.45f);
                    Assert.IsTrue(host.Game.Ride.ElevatorFrame);
                    Photo("tv");
                    Click(host.transform,"T  Switch off");
                    Assert.IsFalse(host.Game.Ride.ScreenOn);
                }
                else
                {
                    if(id==7)host.Game.ToggleMask();
                    yield return null;
                    Photo("guest"+id);
                }
            }
            host.Game.Force(new Visit(host.manual.passengers[1],true));
            yield return new WaitForSeconds(1.51f);
            host.Game.Decide(true);yield return new WaitForSeconds(2.14f);
            host.Game.Speak(Reply.Silence);
            host.Game.ChooseFloor(21);
            yield return new WaitForSeconds(1.37f);
            Assert.IsTrue(host.cabin.Looking());
            host.cabin.eyes.transform.Rotate(0,71,0);
            yield return new WaitForSeconds(.88f);
            Assert.AreEqual(Stage.Penalty,host.Game.State);
            ShiftProgress.Menu();
            yield return null;yield return null;
            Assert.IsNotNull(Object.FindFirstObjectByType<MainMenu>());
        }
    }
}
#endif
