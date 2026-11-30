using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace LimpaDrop
{
    [BepInPlugin("yuri.LimpaDrop", "Limpa Drop", "1.0.6")]
    public class Plugin : BaseUnityPlugin
    {
        ConfigEntry<bool> Ligado;
        ConfigEntry<KeyboardShortcut> Tecla;
        ConfigEntry<float> Raio;
        ConfigEntry<bool> MundoTodo;
        FieldInfo campoZdos;

        void Awake()
        {
            Ligado = Config.Bind("Geral", "Ligado", true, "Apaga o drop no chao. So no seu jogo.");
            Tecla = Config.Bind("Geral", "Tecla", new KeyboardShortcut(KeyCode.F9), "Tecla que limpa o drop.");
            Raio = Config.Bind("Geral", "Raio", 12f, new ConfigDescription("Distancia em metros. De 3 a 80.", new AcceptableValueRange<float>(3f, 80f)));
            MundoTodo = Config.Bind("Geral", "Mundo todo", false, "Ligado, a tecla apaga o drop do mundo inteiro. Desligado, so a distancia.");
            float atual = Raio.Value;
            if (float.IsNaN(atual) || float.IsInfinity(atual) || atual < 3f || atual > 80f)
            {
                Raio.Value = 12f;
                Config.Save();
            }
            campoZdos = typeof(ZDOMan).GetField("m_objectsByID", BindingFlags.Instance | BindingFlags.NonPublic);
            Logger.LogInfo("Limpa Drop 1.0.6");
        }

        void Update()
        {
            if (!Ligado.Value)
                return;
            if (!Tecla.Value.IsDown())
                return;
            Player jogador = Player.m_localPlayer;
            if (jogador == null || jogador.IsDead())
                return;
            if (!PodeAgir(jogador))
                return;
            if (MundoTodo.Value)
                LimparMundo(jogador);
            else
                LimparPerto(jogador);
        }

        void LimparPerto(Player jogador)
        {
            float raio = Raio.Value;
            if (float.IsNaN(raio) || float.IsInfinity(raio) || raio < 3f)
                raio = 3f;
            if (raio > 80f)
                raio = 80f;
            int n = ApagarCarregados(jogador.transform.position, raio * raio);
            if (n == 0)
                jogador.Message(MessageHud.MessageType.Center, "Nao tem drop perto.", 0, null, true);
            else
                jogador.Message(MessageHud.MessageType.Center, "Drop perto limpo. " + n + ".", 0, null, true);
            Logger.LogInfo("Drop limpo " + n);
        }

        void LimparMundo(Player jogador)
        {
            if (ZNet.instance == null || !ZNet.instance.IsServer())
            {
                jogador.Message(MessageHud.MessageType.Center, "O mundo inteiro so limpa no seu jogo.", 0, null, true);
                LimparPerto(jogador);
                return;
            }
            int n = ApagarCarregados(jogador.transform.position, 0f);
            n += ApagarLonge();
            if (n == 0)
                jogador.Message(MessageHud.MessageType.Center, "Nao tem drop no mundo.", 0, null, true);
            else
                jogador.Message(MessageHud.MessageType.Center, "Mundo limpo. " + n + " drops.", 0, null, true);
            Logger.LogInfo("Mundo limpo " + n);
        }

        int ApagarCarregados(Vector3 pos, float raio2)
        {
            ItemDrop[] todos = UnityEngine.Object.FindObjectsOfType<ItemDrop>();
            int n = 0;
            if (todos == null)
                return 0;
            for (int i = 0; i < todos.Length; i++)
            {
                ItemDrop drop = todos[i];
                if (drop == null || !EhDrop(drop.gameObject))
                    continue;
                if (raio2 > 0f && (drop.transform.position - pos).sqrMagnitude > raio2)
                    continue;
                if (Apagar(drop.gameObject))
                    n++;
            }
            return n;
        }

        int ApagarLonge()
        {
            ZDOMan homem = ZDOMan.instance;
            ZNetScene cena = ZNetScene.instance;
            if (homem == null || cena == null || campoZdos == null)
                return 0;
            IDictionary mapa = campoZdos.GetValue(homem) as IDictionary;
            if (mapa == null)
                return 0;
            List<ZDO> alvos = new List<ZDO>();
            foreach (DictionaryEntry par in mapa)
            {
                ZDO zdo = par.Value as ZDO;
                if (zdo == null || !zdo.IsValid())
                    continue;
                GameObject prefab = cena.GetPrefab(zdo.GetPrefab());
                if (prefab == null || !EhDrop(prefab))
                    continue;
                if (cena.FindInstance(zdo) != null)
                    continue;
                alvos.Add(zdo);
            }
            int n = 0;
            for (int i = 0; i < alvos.Count; i++)
            {
                ZDO zdo = alvos[i];
                if (zdo == null || !zdo.IsValid())
                    continue;
                homem.DestroyZDO(zdo);
                n++;
            }
            return n;
        }

        static bool EhDrop(GameObject go)
        {
            if (go == null)
                return false;
            ItemDrop drop = go.GetComponent<ItemDrop>();
            if (drop == null || drop.IsPiece())
                return false;
            if (go.GetComponent<TombStone>() != null)
                return false;
            if (go.GetComponent<ItemStand>() != null)
                return false;
            if (go.GetComponent<ArmorStand>() != null)
                return false;
            if (go.GetComponent<Container>() != null)
                return false;
            if (go.GetComponent<Pickable>() != null)
                return false;
            if (go.GetComponent<Character>() != null)
                return false;
            if (EhProtegido(go.transform))
                return false;
            return true;
        }

        static bool PodeAgir(Player jogador)
        {
            MethodInfo metodo = typeof(Player).GetMethod("TakeInput", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (metodo == null)
                return true;
            object valor = metodo.Invoke(jogador, null);
            return valor is bool && (bool)valor;
        }

        static bool EhProtegido(Transform atual)
        {
            while (atual != null)
            {
                string nome = atual.name;
                if (nome != null)
                {
                    string baixo = nome.ToLowerInvariant();
                    if (baixo.IndexOf("tomb") >= 0)
                        return true;
                    if (baixo.IndexOf("itemstand") >= 0)
                        return true;
                    if (baixo.IndexOf("armorstand") >= 0)
                        return true;
                }
                atual = atual.parent;
            }
            return false;
        }

        static bool Apagar(GameObject go)
        {
            if (go == null)
                return false;
            ZNetView visao = go.GetComponent<ZNetView>();
            if (visao != null && visao.IsValid())
            {
                if (!visao.IsOwner())
                    visao.ClaimOwnership();
                visao.Destroy();
                return true;
            }
            UnityEngine.Object.Destroy(go);
            return true;
        }
    }
}