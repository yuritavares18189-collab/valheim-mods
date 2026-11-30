using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace TudoLiberado
{
    [BepInPlugin("yuri.TudoLiberado", "Tudo Liberado", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static Plugin Inst;
        ConfigEntry<bool> Ligado;
        static List<string> receitas;
        static List<string> pecas;
        static List<string> estacoes;
        static List<string> materiais;

        void Awake()
        {
            Inst = this;
            Ligado = Config.Bind("Geral", "Ligado", true, "Libera receita, peça e estação de uma vez. So no seu jogo.");
            new Harmony("yuri.TudoLiberado").PatchAll(typeof(Plugin).Assembly);
            Logger.LogInfo("Tudo Liberado 1.0.0");
        }

        public static bool Ativo(Player jogador)
        {
            if (Inst == null || !Inst.Ligado.Value)
                return false;
            return jogador != null && jogador == Player.m_localPlayer;
        }

        public static void Preparar(HashSet<string> conhecidas, Dictionary<string, int> estacoesConhecidas, HashSet<string> materiaisConhecidos, PieceTable martelo)
        {
            if (conhecidas == null)
                return;
            if (!ListaPronta())
                return;
            for (int i = 0; i < receitas.Count; i++)
                conhecidas.Add(receitas[i]);
            for (int i = 0; i < pecas.Count; i++)
                conhecidas.Add(pecas[i]);
            if (martelo != null)
                GuardarPecas(martelo, pecas);
            for (int i = 0; i < pecas.Count; i++)
                conhecidas.Add(pecas[i]);
            if (materiaisConhecidos != null)
            {
                for (int i = 0; i < materiais.Count; i++)
                    materiaisConhecidos.Add(materiais[i]);
            }
            if (estacoesConhecidas != null)
            {
                for (int i = 0; i < estacoes.Count; i++)
                    estacoesConhecidas[estacoes[i]] = 100;
            }
        }

        static bool ListaPronta()
        {
            if (receitas != null)
                return true;
            ObjectDB banco = ObjectDB.instance;
            ZNetScene cena = ZNetScene.instance;
            if (banco == null || cena == null || banco.m_recipes == null || cena.m_prefabs == null)
                return false;
            receitas = new List<string>();
            pecas = new List<string>();
            estacoes = new List<string>();
            materiais = new List<string>();
            for (int i = 0; i < banco.m_recipes.Count; i++)
            {
                Recipe receita = banco.m_recipes[i];
                string nome = NomeReceita(receita);
                if (nome != "")
                    receitas.Add(nome);
            }
            if (banco.m_items != null)
            {
                for (int i = 0; i < banco.m_items.Count; i++)
                    OlharObjeto(banco.m_items[i]);
            }
            for (int i = 0; i < cena.m_prefabs.Count; i++)
                OlharObjeto(cena.m_prefabs[i]);
            return true;
        }

        static void OlharObjeto(GameObject go)
        {
            if (go == null)
                return;
            ItemDrop drop = go.GetComponent<ItemDrop>();
            if (drop != null && drop.m_itemData != null && drop.m_itemData.m_shared != null)
            {
                string nome = drop.m_itemData.m_shared.m_name;
                if (nome != null && nome != "" && DlcOk(drop.m_itemData.m_shared.m_dlc))
                    materiais.Add(nome);
            }
            CraftingStation estacao = go.GetComponent<CraftingStation>();
            if (estacao == null)
                estacao = go.GetComponentInChildren<CraftingStation>();
            if (estacao != null && estacao.m_name != null && estacao.m_name != "" && !estacoes.Contains(estacao.m_name))
                estacoes.Add(estacao.m_name);
            PieceTable tabela = go.GetComponent<PieceTable>();
            if (tabela == null)
                tabela = go.GetComponentInChildren<PieceTable>();
            GuardarPecas(tabela, pecas);
        }

        static void GuardarPecas(PieceTable tabela, List<string> destino)
        {
            if (tabela == null || tabela.m_pieces == null || destino == null)
                return;
            for (int i = 0; i < tabela.m_pieces.Count; i++)
            {
                GameObject go = tabela.m_pieces[i];
                if (go == null)
                    continue;
                Piece peca = go.GetComponent<Piece>();
                if (peca == null || peca.m_name == null || peca.m_name == "")
                    continue;
                if (!peca.m_enabled)
                    continue;
                if (!DlcOk(peca.m_dlc))
                    continue;
                if (!destino.Contains(peca.m_name))
                    destino.Add(peca.m_name);
            }
        }

        public static string NomeReceita(Recipe receita)
        {
            if (receita == null || receita.m_item == null || receita.m_item.m_itemData == null || receita.m_item.m_itemData.m_shared == null)
                return "";
            if (!DlcOk(receita.m_item.m_itemData.m_shared.m_dlc))
                return "";
            string nome = receita.m_item.m_itemData.m_shared.m_name;
            if (nome == null)
                return "";
            return nome;
        }

        public static bool DlcOk(string dlc)
        {
            if (dlc == null || dlc == "")
                return true;
            if (DLCMan.instance == null)
                return true;
            return DLCMan.instance.IsDLCInstalled(dlc);
        }

        [HarmonyPatch(typeof(Player), "UpdateKnownRecipesList")]
        static class AoConhecer
        {
            static void Prefix(Player __instance, HashSet<string> ___m_knownRecipes, Dictionary<string, int> ___m_knownStations, HashSet<string> ___m_knownMaterial, PieceTable ___m_buildPieces)
            {
                if (!Ativo(__instance))
                    return;
                Preparar(___m_knownRecipes, ___m_knownStations, ___m_knownMaterial, ___m_buildPieces);
            }
        }

        [HarmonyPatch(typeof(Player), "HaveRequirements", new System.Type[] { typeof(Piece), typeof(Player.RequirementMode) })]
        static class PecaConhecida
        {
            static void Postfix(Player __instance, Player.RequirementMode mode, ref bool __result)
            {
                if (mode != Player.RequirementMode.IsKnown)
                    return;
                if (!Ativo(__instance))
                    return;
                __result = true;
            }
        }

        [HarmonyPatch(typeof(Player), "RequiredCraftingStation")]
        static class MesaAlcanca
        {
            static void Postfix(Player __instance, Recipe recipe, int qualityLevel, ref bool __result)
            {
                if (__result || recipe == null || !Ativo(__instance))
                    return;
                CraftingStation precisa = recipe.GetRequiredStation(qualityLevel);
                if (precisa == null)
                {
                    __result = true;
                    return;
                }
                CraftingStation atual = __instance.GetCurrentCraftingStation();
                if (atual != null && atual.m_name == precisa.m_name)
                    __result = true;
            }
        }

        [HarmonyPatch(typeof(Player), "GetAvailableRecipes")]
        static class Cardapio
        {
            static void Postfix(Player __instance, List<Recipe> available)
            {
                if (available == null || !Ativo(__instance))
                    return;
                ObjectDB banco = ObjectDB.instance;
                if (banco == null || banco.m_recipes == null)
                    return;
                for (int i = 0; i < banco.m_recipes.Count; i++)
                {
                    Recipe receita = banco.m_recipes[i];
                    if (NomeReceita(receita) == "")
                        continue;
                    if (available.Contains(receita))
                        continue;
                    if (!__instance.RequiredCraftingStation(receita, 1, true))
                        continue;
                    available.Add(receita);
                }
            }
        }
    }
}
