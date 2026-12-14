using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Operator=BlackoutProtocol.Squad.Operator;

namespace BlackoutProtocol.Tests
{
    public sealed class Day2ContractTests
    {
        [TestCase("Alpha",0,100,0.92f,1.2f)]
        [TestCase("Bravo",1,80,1f,0.7f)]
        [TestCase("Charlie",2,90,1f,1f)]
        public void ProfilesMatchGdd(string name,int id,int health,float speed,float noise)
        {
            var profile=AssetDatabase.LoadAssetAtPath<OperatorProfile>("Assets/_Project/Data/Operators/"+name+".asset");
            Assert.That(profile,Is.Not.Null); Assert.That(profile.IsValid,Is.True);
            Assert.That(profile.Id,Is.EqualTo(id)); Assert.That(profile.MaxHealth,Is.EqualTo(health));
            Assert.That(profile.WalkingSpeed,Is.EqualTo(2.2f*speed).Within(0.0001f));
            Assert.That(profile.MovementNoiseMultiplier,Is.EqualTo(noise));
        }

        [Test]
        public void InteractablePreservesConcreteOperatorContract()
        {
            foreach (string name in new[] {"CanInteract","GetDuration","Begin","Complete","Cancel"})
            {
                var method=typeof(IInteractable).GetMethod(name);
                Assert.That(method,Is.Not.Null); Assert.That(method.GetParameters().Length,Is.EqualTo(1));
                Assert.That(method.GetParameters()[0].ParameterType,Is.EqualTo(typeof(Operator)));
            }
            Assert.That(typeof(IInteractable).GetMethod("CanInteract").ReturnType,Is.EqualTo(typeof(bool)));
            Assert.That(typeof(IInteractable).GetMethod("GetDuration").ReturnType,Is.EqualTo(typeof(float)));
            Assert.That(typeof(IDetectable).GetProperty("SampleWeights").PropertyType,Is.EqualTo(typeof(float[])));
        }

        [Test]
        public void GameplayBindingsResolveToRealKeyboardAndMouseControls()
        {
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                var asset=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Settings/BlackoutInput.inputactions");
                foreach (InputActionMap map in asset.actionMaps)
                    foreach (InputBinding binding in map.bindings)
                    {
                        if (binding.isComposite) continue;
                        InputDevice device=binding.path.StartsWith("<Keyboard>")?(InputDevice)keyboard:mouse;
                        Assert.That(InputControlPath.TryFindControl(device,binding.path),Is.Not.Null,"Unresolved control: "+binding.path);
                    }
            }
            finally { InputSystem.RemoveDevice(mouse); InputSystem.RemoveDevice(keyboard); }
        }

        [Test]
        public void InputHasRequiredSelectionsAndBothControlModifiers()
        {
            var asset=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Settings/BlackoutInput.inputactions");
            foreach (string name in new[] {"Point","Select","Move","Select1","Select2","Select3","Cycle","SelectAll","AdditiveSelection"})
                Assert.That(asset.FindAction("Gameplay/"+name),Is.Not.Null);
            var all=asset.FindAction("Gameplay/SelectAll"); bool left=false,right=false;
            foreach (var binding in all.bindings) { left|=binding.path=="<Keyboard>/leftCtrl"; right|=binding.path=="<Keyboard>/rightCtrl"; }
            Assert.That(left&&right,Is.True); Assert.That(asset.FindAction("Tactical/SuppressPan"),Is.Not.Null);
        }
    }
}
