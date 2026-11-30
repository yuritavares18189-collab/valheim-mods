using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace FundeAtributo
{
    [BepInPlugin("yuri.HerancaDeAtributos", "Herança de Atributos", "1.0.29")]
    public class Plugin : BaseUnityPlugin
    {
        public static Plugin Inst;
        public static bool Aberto;
        static int quadroSemPausa;
        public static List<string> EfeitosLigados = new List<string>();

        const string Chave = "yuri.funde";

        ConfigEntry<bool> Ligado;
        ConfigEntry<string> Tecla;
        ConfigEntry<int> Largura;
        ConfigEntry<int> Altura;
        public static System.Reflection.FieldInfo CampoMelhoria;
        public static Dictionary<string, string> DadosMelhoria;
        public static string NomeMelhoria;
        public static string PrefabMelhoria;
        public static int DentroMelhoria;
        ItemDrop.ItemData origem;
        ItemDrop.ItemData destino;
        Vector2 rolagem;
        Vector2 rolagemTexto;

        void Awake()
        {
            Inst = this;
            Ligado = Config.Bind("Geral", "Ligado", true, "Escudo com escudo: o que fica guarda o aparar, a adrenalina de aparo e a defesa mais alta. Roupa passa o efeito. So no seu jogo.");
            Tecla = Config.Bind("Geral", "Tecla", "F7", "Tecla que abre a janela.");
            Largura = Config.Bind("Geral", "Eixo X", LerNumero("Largura", 552), new ConfigDescription("Largura da janela do F7.", new AcceptableValueRange<int>(360, 1600)));
            Altura = Config.Bind("Geral", "Eixo Y", LerNumero("Altura", 700), new ConfigDescription("Altura da janela do F7.", new AcceptableValueRange<int>(360, 1400)));
            CampoMelhoria = typeof(InventoryGui).GetField("m_craftUpgradeItem", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Harmony harmonia = new Harmony("yuri.HerancaDeAtributos");
            try
            {
                harmonia.PatchAll(typeof(Plugin).Assembly);
            }
            catch (Exception falha)
            {
                Logger.LogError("A janela do F7 abre mesmo assim. Um remendo falhou: " + falha.Message);
            }
            Logger.LogInfo("Herança de Atributos 1.0.29");
        }

        int LerNumero(string chave, int padrao)
        {
            try
            {
                string caminho = Config.ConfigFilePath;
                if (!System.IO.File.Exists(caminho))
                    return padrao;
                string[] linhas = System.IO.File.ReadAllLines(caminho);
                string prefixo = chave + " = ";
                for (int i = 0; i < linhas.Length; i++)
                {
                    string linha = linhas[i].Trim();
                    if (!linha.StartsWith(prefixo))
                        continue;
                    int n;
                    if (int.TryParse(linha.Substring(prefixo.Length).Trim(), out n))
                        return n;
                }
            }
            catch
            {
            }
            return padrao;
        }

        void Update()
        {
            if (!Ligado.Value || Player.m_localPlayer == null)
            {
                if (Aberto)
                    Aberto = false;
                return;
            }
            if (Input.GetKeyDown(LerTecla()))
                Aberto = !Aberto;
            if (Aberto && Input.GetKeyDown(KeyCode.Escape))
            {
                Aberto = false;
                quadroSemPausa = Time.frameCount;
            }
            ManterEfeitos(Player.m_localPlayer);
        }

        KeyCode LerTecla()
        {
            try
            {
                return (KeyCode)Enum.Parse(typeof(KeyCode), Tecla.Value);
            }
            catch
            {
                return KeyCode.F7;
            }
        }

        static Texture2D fundo;
        static GUIStyle titulo;
        static GUIStyle texto;

        static Texture2D Fundo()
        {
            if (fundo != null)
                return fundo;
            fundo = new Texture2D(1, 1);
            fundo.SetPixel(0, 0, new Color(0.06f, 0.06f, 0.06f, 0.96f));
            fundo.Apply();
            return fundo;
        }

        static void GarantirEstilo()
        {
            if (texto != null)
                return;
            texto = new GUIStyle(GUI.skin.label);
            texto.fontSize = 16;
            texto.wordWrap = true;
            texto.richText = false;
            texto.normal.textColor = Color.white;
            texto.padding = new RectOffset(0, 0, 2, 8);
            titulo = new GUIStyle(texto);
            titulo.fontSize = 22;
            titulo.padding = new RectOffset(0, 0, 0, 10);
        }

        static void Linha(string frase, GUIStyle estilo, float largura)
        {
            float altura = estilo.CalcHeight(new GUIContent(frase), largura);
            if (altura < estilo.fontSize + 8f)
                altura = estilo.fontSize + 8f;
            GUILayout.Label(frase, estilo, GUILayout.Width(largura), GUILayout.Height(altura));
        }

        void OnGUI()
        {
            if (!Aberto || !Ligado.Value || Player.m_localPlayer == null)
                return;
            GarantirEstilo();
            float caixaL = Largura.Value;
            float caixaA = Altura.Value;
            if (caixaL < 420f)
                caixaL = 420f;
            if (caixaA < 520f)
                caixaA = 520f;
            Rect caixa = new Rect(20f, 20f, caixaL, caixaA);
            GUI.DrawTexture(caixa, Fundo());
            GUI.BeginGroup(caixa);
            float x = 12f;
            float w = caixaL - 24f;
            float y = 10f;
            GUI.Label(new Rect(x, y, w, 28f), "Herança de Atributos", titulo);
            y += 30f;
            string ajuda = "Berloque passa a habilidade. Cajado solta a magia sem te acertar. Escudo guarda o aparar. A peça que some também deixa de 15 a 20% dos números. Com a janela aberta o personagem não anda.";
            float ajudaAlt = texto.CalcHeight(new GUIContent(ajuda), w);
            if (ajudaAlt < 36f)
                ajudaAlt = 36f;
            if (ajudaAlt > 78f)
                ajudaAlt = 78f;
            GUI.Label(new Rect(x, y, w, ajudaAlt), ajuda, texto);
            y += ajudaAlt + 8f;
            float botoesAlt = 34f;
            float resumoAlt = 72f;
            float yBotoes = caixaA - 12f - botoesAlt;
            float yResumo = yBotoes - 8f - resumoAlt;
            float listaAlt = yResumo - 8f - y;
            if (listaAlt < 90f)
                listaAlt = 90f;
            List<ItemDrop.ItemData> itens = Itens(Player.m_localPlayer);
            float linha = 28f;
            float conteudoAlt = itens.Count * linha;
            if (conteudoAlt < listaAlt)
                conteudoAlt = listaAlt;
            Rect vista = new Rect(x, y, w, listaAlt);
            Rect conteudo = new Rect(0f, 0f, w - 18f, conteudoAlt);
            rolagem = GUI.BeginScrollView(vista, rolagem, conteudo);
            for (int i = 0; i < itens.Count; i++)
            {
                ItemDrop.ItemData item = itens[i];
                string marca = "";
                if (item == origem)
                    marca = "  [doa]";
                else if (item == destino)
                    marca = "  [recebe]";
                if (GUI.Button(new Rect(0f, i * linha, w - 18f, linha - 2f), Nome(item) + marca))
                    Escolher(item);
            }
            GUI.EndScrollView();
            string resumo = Resumo();
            float resumoTexto = texto.CalcHeight(new GUIContent(resumo), w - 18f);
            if (resumoTexto < resumoAlt)
                resumoTexto = resumoAlt;
            rolagemTexto = GUI.BeginScrollView(new Rect(x, yResumo, w, resumoAlt), rolagemTexto, new Rect(0f, 0f, w - 18f, resumoTexto));
            GUI.Label(new Rect(0f, 0f, w - 18f, resumoTexto), resumo, texto);
            GUI.EndScrollView();
            float bw = (w - 16f) / 3f;
            if (GUI.Button(new Rect(x, yBotoes, bw, botoesAlt), "Fundir"))
                Fundir(Player.m_localPlayer);
            if (GUI.Button(new Rect(x + bw + 8f, yBotoes, bw, botoesAlt), "Limpar"))
            {
                origem = null;
                destino = null;
            }
            if (GUI.Button(new Rect(x + (bw + 8f) * 2f, yBotoes, bw, botoesAlt), "Fechar"))
                Aberto = false;
            GUI.EndGroup();
        }

        void Escolher(ItemDrop.ItemData item)
        {
            if (origem == null || origem == item)
            {
                origem = item;
                if (destino == item)
                    destino = null;
                return;
            }
            destino = item;
        }

        string Resumo()
        {
            if (origem == null)
                return "Nenhuma peça doando.";
            if (destino == null)
                return "Doa: " + Nome(origem) + ". Escolhe quem recebe.";
            return "Doa: " + Nome(origem) + "  ->  Recebe: " + Nome(destino) + "\n" + TextoPassa(origem);
        }

        void Fundir(Player jogador)
        {
            if (origem == null || destino == null || origem == destino)
            {
                Avisar(jogador, "Escolhe duas peças diferentes.");
                return;
            }
            if (!jogador.GetInventory().ContainsItem(origem) || !jogador.GetInventory().ContainsItem(destino))
            {
                Avisar(jogador, "A peça não está mais na bolsa.");
                origem = null;
                destino = null;
                return;
            }
            if (Familia(origem) == 0 || Familia(origem) != Familia(destino))
            {
                Avisar(jogador, "Só junta o mesmo tipo. Amuleto funde com pingente.");
                return;
            }
            if (Familia(origem) == 5 && PodeEquipar(origem) && !PodeEquipar(destino))
            {
                ItemDrop.ItemData troca = origem;
                origem = destino;
                destino = troca;
            }
            if (Familia(origem) == 4 && EhPingente(origem) && !EhPingente(destino))
            {
                ItemDrop.ItemData troca = origem;
                origem = destino;
                destino = troca;
            }
            Bonus extra = LerDoItem(origem);
            if (!extra.Tem() && Familia(origem) != 4 && !TemNumero(origem))
            {
                Avisar(jogador, "Essa peça não tem atributo pra passar.");
                return;
            }
            Bonus ja = LerGravado(destino);
            string fatiaAntiga = ja.fatia;
            if (Familia(destino) == 2)
                ja = Juntar(ja, LerDoItem(destino));
            Bonus junto = Juntar(ja, extra);
            int sorteio = UnityEngine.Random.Range(15, 21);
            junto.fatia = SomarFatia(fatiaAntiga, FatiaNova(origem, sorteio * 0.01f));
            if (origem.m_equipped)
                jogador.UnequipItem(origem, false);
            if (!jogador.GetInventory().RemoveOneItem(origem))
            {
                Avisar(jogador, "Não deu pra tirar a peça que doa.");
                return;
            }
            Gravar(destino, junto);
            string aviso;
            if (Familia(destino) == 2)
                aviso = "O escudo que ficou guarda o aparar, a adrenalina de aparo e a defesa mais alta.";
            else if (Familia(destino) == 4)
                aviso = "Virou um só. O que fica usa a habilidade de todos e sobrou um espaço na bolsa.";
            else if (Familia(destino) == 5)
                aviso = "A ferramenta que ficou abre, procura e ilumina no lugar das outras.";
            else if (extra.projeteis != null && extra.projeteis != "")
                aviso = "O cajado que ficou solta a magia de todos. Ela não te acerta e não se multiplica.";
            else
                aviso = "Atributo passado pra " + Nome(destino) + ".";
            Avisar(jogador, aviso + " Também foi " + sorteio.ToString() + "% dos números.");
            origem = null;
            destino = null;
            ManterEfeitos(jogador);
        }

        static void Avisar(Player jogador, string texto)
        {
            jogador.Message(MessageHud.MessageType.Center, texto, 0, null, true);
        }

        static int Familia(ItemDrop.ItemData item)
        {
            if (item == null || item.m_shared == null)
                return 0;
            ItemDrop.ItemData.ItemType tipo = item.m_shared.m_itemType;
            if (tipo == ItemDrop.ItemData.ItemType.OneHandedWeapon || tipo == ItemDrop.ItemData.ItemType.TwoHandedWeapon || tipo == ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft || tipo == ItemDrop.ItemData.ItemType.Bow || tipo == ItemDrop.ItemData.ItemType.Torch)
                return 1;
            if (tipo == ItemDrop.ItemData.ItemType.Shield)
                return 2;
            if (tipo == ItemDrop.ItemData.ItemType.Helmet || tipo == ItemDrop.ItemData.ItemType.Chest || tipo == ItemDrop.ItemData.ItemType.Legs || tipo == ItemDrop.ItemData.ItemType.Hands || tipo == ItemDrop.ItemData.ItemType.Shoulder)
                return 3;
            if (tipo == ItemDrop.ItemData.ItemType.Trinket || EhAmuleto(item))
                return 4;
            if (EhFerramenta(item))
                return 5;
            return 0;
        }

        static bool PodeEquipar(ItemDrop.ItemData item)
        {
            if (item == null || item.m_shared == null)
                return false;
            return item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Utility || item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trinket;
        }

        static bool EhFerramenta(ItemDrop.ItemData item)
        {
            if (item == null || item.m_shared == null)
                return false;
            if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Utility)
                return true;
            if (item.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Misc)
                return false;
            string nome = item.m_shared.m_name == null ? "" : item.m_shared.m_name.ToLowerInvariant();
            if (nome.Contains("key") || nome.Contains("crypt") || nome.Contains("seal") || nome.Contains("queen") || nome.Contains("yagluth") || nome.Contains("fader") || nome.Contains("dvergr") || nome.Contains("wish") || nome.Contains("wisp") || nome.Contains("demister"))
                return true;
            return false;
        }

        static bool EhPingente(ItemDrop.ItemData item)
        {
            if (item == null || item.m_shared == null)
                return false;
            return item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trinket;
        }

        static bool EhAmuleto(ItemDrop.ItemData item)
        {
            if (item == null || item.m_shared == null)
                return false;
            if (NomeCombina(item, "amulet") || NomeCombina(item, "trinket") || NomeCombina(item, "necklace") || NomeCombina(item, "pendant") || NomeCombina(item, "talisman") || NomeCombina(item, "charm"))
                return true;
            return false;
        }

        static bool NomeCombina(ItemDrop.ItemData item, string pedaco)
        {
            string nome = item.m_shared.m_name == null ? "" : item.m_shared.m_name.ToLowerInvariant();
            if (nome.Contains(pedaco))
                return true;
            if (item.m_dropPrefab != null && item.m_dropPrefab.name != null && item.m_dropPrefab.name.ToLowerInvariant().Contains(pedaco))
                return true;
            return false;
        }

        static bool EhCajado(ItemDrop.ItemData item)
        {
            if (item == null || item.m_shared == null)
                return false;
            Skills.SkillType habilidade = item.m_shared.m_skillType;
            if (habilidade == Skills.SkillType.ElementalMagic || habilidade == Skills.SkillType.BloodMagic)
                return true;
            if (NomeCombina(item, "staff") || NomeCombina(item, "dundr") || NomeCombina(item, "trollstav"))
                return true;
            return false;
        }

        static void GuardarCajado(ItemDrop.ItemData item, Bonus bonus)
        {
            if (!EhCajado(item))
                return;
            if (item.m_dropPrefab != null && item.m_dropPrefab.name != null && item.m_dropPrefab.name != "")
            {
                bonus.projeteis = Acrescentar(bonus.projeteis, "c:" + item.m_dropPrefab.name);
                return;
            }
            if (item.m_shared.m_attack != null && item.m_shared.m_attack.m_attackProjectile != null)
                bonus.projeteis = Acrescentar(bonus.projeteis, "p:" + item.m_shared.m_attack.m_attackProjectile.name);
        }

        static List<ItemDrop.ItemData> Itens(Player jogador)
        {
            List<ItemDrop.ItemData> todos = jogador.GetInventory().GetAllItems();
            List<ItemDrop.ItemData> lista = new List<ItemDrop.ItemData>();
            for (int i = 0; i < todos.Count; i++)
            {
                if (Familia(todos[i]) != 0)
                    lista.Add(todos[i]);
            }
            return lista;
        }

        static string Nome(ItemDrop.ItemData item)
        {
            string bruto = item.m_shared.m_name;
            string bonito = bruto;
            if (Localization.instance != null)
                bonito = Localization.instance.Localize(bruto);
            return bonito + "  q" + item.m_quality.ToString();
        }

        static Bonus LerDoItem(ItemDrop.ItemData item)
        {
            Bonus bonus = LerGravado(item);
            medindo = true;
            HitData.DamageTypes dano;
            float bloqueioItem;
            float defesaItem;
            try
            {
                dano = item.GetDamage();
                bloqueioItem = item.GetBaseBlockPower();
                defesaItem = item.GetDeflectionForce();
            }
            finally
            {
                medindo = false;
            }
            bonus.fogo = Maior(bonus.fogo, dano.m_fire);
            bonus.gelo = Maior(bonus.gelo, dano.m_frost);
            bonus.raio = Maior(bonus.raio, dano.m_lightning);
            bonus.veneno = Maior(bonus.veneno, dano.m_poison);
            bonus.espirito = Maior(bonus.espirito, dano.m_spirit);
            if (item.m_shared.m_damageModifiers != null)
            {
                for (int i = 0; i < item.m_shared.m_damageModifiers.Count; i++)
                {
                    HitData.DamageModPair par = item.m_shared.m_damageModifiers[i];
                    if (Forca(par.m_modifier) >= 3)
                        bonus.resistencias = PorRes(bonus.resistencias, par.m_type, par.m_modifier);
                }
            }
            bonus.equipar = Acrescentar(bonus.equipar, NomeEfeito(item.m_shared.m_equipStatusEffect));
            bonus.equipar = Acrescentar(bonus.equipar, NomeEfeito(item.m_shared.m_setStatusEffect));
            if (item.m_shared.m_homeItemsStaminaModifier < 0f)
                bonus.vigorCasa = MaisUtil(bonus.vigorCasa, item.m_shared.m_homeItemsStaminaModifier);
            bonus.ataque = Acrescentar(bonus.ataque, NomeEfeito(item.m_shared.m_attackStatusEffect));
            bonus.bloqueio = Maior(bonus.bloqueio, bloqueioItem);
            bonus.defesa = Maior(bonus.defesa, defesaItem);
            bonus.aparar = Maior(bonus.aparar, item.m_shared.m_timedBlockBonus);
            bonus.adrenalina = Maior(bonus.adrenalina, item.m_shared.m_perfectBlockAdrenaline);
            bonus.parada = Acrescentar(bonus.parada, NomeEfeito(item.m_shared.m_perfectBlockStatusEffect));
            bonus.modificadores = SomarMod(bonus.modificadores, ModificadoresDoItem(item));
            if (EhCajado(item))
                GuardarCajado(item, bonus);
            if (Familia(item) == 5 && item.m_shared.m_name != null)
                bonus.funcoes = Acrescentar(bonus.funcoes, item.m_shared.m_name);
            return bonus;
        }

        static float MaisUtil(float a, float b)
        {
            if (a >= 0f)
                return b < 0f ? b : a;
            if (b >= 0f)
                return a;
            if (a < b)
                return a;
            return b;
        }

        static float Maior(float a, float b)
        {
            if (a > b)
                return a;
            return b;
        }

        static Bonus Juntar(Bonus ja, Bonus extra)
        {
            Bonus junto = new Bonus();
            junto.fogo = Maior(ja.fogo, extra.fogo);
            junto.gelo = Maior(ja.gelo, extra.gelo);
            junto.raio = Maior(ja.raio, extra.raio);
            junto.veneno = Maior(ja.veneno, extra.veneno);
            junto.espirito = Maior(ja.espirito, extra.espirito);
            junto.resistencias = MesclarRes(ja.resistencias, extra.resistencias);
            junto.equipar = JuntarNomes(ja.equipar, extra.equipar);
            junto.ataque = JuntarNomes(ja.ataque, extra.ataque);
            junto.bloqueio = Maior(ja.bloqueio, extra.bloqueio);
            junto.defesa = Maior(ja.defesa, extra.defesa);
            junto.aparar = Maior(ja.aparar, extra.aparar);
            junto.adrenalina = Maior(ja.adrenalina, extra.adrenalina);
            junto.parada = JuntarNomes(ja.parada, extra.parada);
            junto.vigorCasa = MaisUtil(ja.vigorCasa, extra.vigorCasa);
            junto.projeteis = JuntarNomes(ja.projeteis, extra.projeteis);
            junto.funcoes = JuntarNomes(ja.funcoes, extra.funcoes);
            junto.modificadores = SomarMod(ja.modificadores, extra.modificadores);
            return junto;
        }

        static string MesclarRes(string a, string b)
        {
            string junto = a;
            string[] partes = (b == null ? "" : b).Split(',');
            for (int i = 0; i < partes.Length; i++)
            {
                string[] kv = partes[i].Split('=');
                if (kv.Length != 2 || kv[0] == "")
                    continue;
                try
                {
                    HitData.DamageType tipo = (HitData.DamageType)Enum.Parse(typeof(HitData.DamageType), kv[0]);
                    HitData.DamageModifier mod = (HitData.DamageModifier)Enum.Parse(typeof(HitData.DamageModifier), kv[1]);
                    junto = PorRes(junto, tipo, mod);
                }
                catch
                {
                }
            }
            return junto;
        }

        static string PorRes(string atual, HitData.DamageType tipo, HitData.DamageModifier mod)
        {
            if (Forca(mod) < 3)
                return atual;
            string nome = tipo.ToString();
            string melhor = mod.ToString();
            int forcaNova = Forca(mod);
            string[] partes = (atual == null ? "" : atual).Split(',');
            string saida = "";
            bool achou = false;
            for (int i = 0; i < partes.Length; i++)
            {
                string[] kv = partes[i].Split('=');
                if (kv.Length != 2 || kv[0] == "")
                    continue;
                string usar = partes[i];
                if (kv[0] == nome)
                {
                    achou = true;
                    try
                    {
                        HitData.DamageModifier velho = (HitData.DamageModifier)Enum.Parse(typeof(HitData.DamageModifier), kv[1]);
                        if (forcaNova > Forca(velho))
                            usar = nome + "=" + melhor;
                    }
                    catch
                    {
                        usar = nome + "=" + melhor;
                    }
                }
                if (saida != "")
                    saida = saida + ",";
                saida = saida + usar;
            }
            if (!achou)
            {
                if (saida != "")
                    saida = saida + ",";
                saida = saida + nome + "=" + melhor;
            }
            return saida;
        }

        static int Forca(HitData.DamageModifier mod)
        {
            if (mod == HitData.DamageModifier.Immune)
                return 6;
            if (mod == HitData.DamageModifier.VeryResistant)
                return 5;
            if (mod == HitData.DamageModifier.Resistant)
                return 4;
            if (mod == HitData.DamageModifier.SlightlyResistant)
                return 3;
            if (mod == HitData.DamageModifier.Ignore)
                return 2;
            if (mod == HitData.DamageModifier.Normal)
                return 1;
            if (mod == HitData.DamageModifier.SlightlyWeak)
                return 0;
            if (mod == HitData.DamageModifier.Weak)
                return -1;
            return -2;
        }

        static bool medindo;

        static bool TemNumero(ItemDrop.ItemData item)
        {
            if (item == null || item.m_shared == null)
                return false;
            medindo = true;
            float armadura;
            float bloqueio;
            HitData.DamageTypes dano;
            try
            {
                armadura = item.GetArmor();
                bloqueio = item.GetBaseBlockPower();
                dano = item.GetDamage();
            }
            finally
            {
                medindo = false;
            }
            if (armadura > 0.5f || bloqueio > 0.5f)
                return true;
            if (item.m_shared.m_backstabBonus > 1.05f)
                return true;
            if (dano.m_blunt > 0.5f || dano.m_slash > 0.5f || dano.m_pierce > 0.5f || dano.m_chop > 0.5f || dano.m_pickaxe > 0.5f)
                return true;
            if (dano.m_fire > 0.5f || dano.m_frost > 0.5f || dano.m_lightning > 0.5f || dano.m_poison > 0.5f || dano.m_spirit > 0.5f)
                return true;
            return false;
        }

        static string FatiaNova(ItemDrop.ItemData item, float taxa)
        {
            float[] v = new float[15];
            if (item == null || item.m_shared == null)
                return "";
            medindo = true;
            HitData.DamageTypes dano;
            float armadura;
            float bloqueio;
            float defesa;
            try
            {
                dano = item.GetDamage();
                armadura = item.GetArmor();
                bloqueio = item.GetBaseBlockPower();
                defesa = item.GetDeflectionForce();
            }
            finally
            {
                medindo = false;
            }
            Bonus gravado = LerGravado(item);
            float[] ja = LerFatia(gravado.fatia);
            v[0] = (dano.m_blunt + ja[0]) * taxa;
            v[1] = (dano.m_slash + ja[1]) * taxa;
            v[2] = (dano.m_pierce + ja[2]) * taxa;
            v[3] = (dano.m_chop + ja[3]) * taxa;
            v[4] = (dano.m_pickaxe + ja[4]) * taxa;
            v[5] = (dano.m_fire + ja[5]) * taxa;
            v[6] = (dano.m_frost + ja[6]) * taxa;
            v[7] = (dano.m_lightning + ja[7]) * taxa;
            v[8] = (dano.m_poison + ja[8]) * taxa;
            v[9] = (dano.m_spirit + ja[9]) * taxa;
            v[10] = (armadura + ja[10]) * taxa;
            v[11] = (bloqueio + ja[11]) * taxa;
            v[12] = (defesa + ja[12]) * taxa;
            float aparar = item.m_shared.m_timedBlockBonus;
            if (gravado.aparar > aparar)
                aparar = gravado.aparar;
            v[13] = (item.m_shared.m_backstabBonus + ja[13]) * taxa;
            v[14] = (aparar + ja[14]) * taxa;
            return TextoFatia(v);
        }

        static string SomarFatia(string a, string b)
        {
            float[] x = LerFatia(a);
            float[] y = LerFatia(b);
            for (int i = 0; i < x.Length; i++)
                x[i] = x[i] + y[i];
            return TextoFatia(x);
        }

        static float[] LerFatia(string texto)
        {
            float[] v = new float[15];
            if (texto == null || texto == "")
                return v;
            string[] partes = texto.Split(',');
            for (int i = 0; i < partes.Length && i < v.Length; i++)
            {
                float n;
                if (float.TryParse(partes[i], NumberStyles.Float, CultureInfo.InvariantCulture, out n))
                    v[i] = n;
            }
            return v;
        }

        public static float Parte(string texto, int indice)
        {
            float[] v = LerFatia(texto);
            if (indice < 0 || indice >= v.Length)
                return 0f;
            return v[indice];
        }

        static string TextoFatia(float[] v)
        {
            bool tem = false;
            for (int i = 0; i < v.Length; i++)
            {
                if (v[i] > 0.0001f || v[i] < -0.0001f)
                    tem = true;
            }
            if (!tem)
                return "";
            string saida = Num(v[0]);
            for (int i = 1; i < v.Length; i++)
                saida = saida + "," + Num(v[i]);
            return saida;
        }

        static void SomarDano(ref HitData.DamageTypes dano, string fatia)
        {
            if (medindo)
                return;
            float[] v = LerFatia(fatia);
            dano.m_blunt += v[0];
            dano.m_slash += v[1];
            dano.m_pierce += v[2];
            dano.m_chop += v[3];
            dano.m_pickaxe += v[4];
            dano.m_fire += v[5];
            dano.m_frost += v[6];
            dano.m_lightning += v[7];
            dano.m_poison += v[8];
            dano.m_spirit += v[9];
        }

        static string DescreverFatia(string fatia)
        {
            float[] v = LerFatia(fatia);
            string texto = "";
            if (v[1] > 0.5f)
                texto = JuntarCurto(texto, "corte " + ((int)v[1]).ToString());
            if (v[0] > 0.5f)
                texto = JuntarCurto(texto, "contusão " + ((int)v[0]).ToString());
            if (v[2] > 0.5f)
                texto = JuntarCurto(texto, "perfuração " + ((int)v[2]).ToString());
            if (v[5] > 0.5f)
                texto = JuntarCurto(texto, "fogo herdado " + ((int)v[5]).ToString());
            if (v[6] > 0.5f)
                texto = JuntarCurto(texto, "gelo herdado " + ((int)v[6]).ToString());
            if (v[7] > 0.5f)
                texto = JuntarCurto(texto, "raio herdado " + ((int)v[7]).ToString());
            if (v[8] > 0.5f)
                texto = JuntarCurto(texto, "veneno herdado " + ((int)v[8]).ToString());
            if (v[9] > 0.5f)
                texto = JuntarCurto(texto, "espírito herdado " + ((int)v[9]).ToString());
            if (v[10] > 0.5f)
                texto = JuntarCurto(texto, "armadura " + ((int)v[10]).ToString());
            if (v[11] > 0.5f)
                texto = JuntarCurto(texto, "bloqueio herdado " + ((int)v[11]).ToString());
            if (v[13] > 0.05f)
                texto = JuntarCurto(texto, "facada nas costas");
            if (texto == "")
                return "";
            return "números " + texto;
        }

        static string JuntarCurto(string texto, string pedaco)
        {
            if (texto == "")
                return pedaco;
            return texto + ", " + pedaco;
        }

        static void Gravar(ItemDrop.ItemData item, Bonus bonus)
        {
            if (item.m_customData == null)
                item.m_customData = new Dictionary<string, string>();
            item.m_customData[Chave] = Num(bonus.fogo) + "|" + Num(bonus.gelo) + "|" + Num(bonus.raio) + "|" + Num(bonus.veneno) + "|" + Num(bonus.espirito) + "|" + Limpo(bonus.resistencias) + "|" + Limpo(bonus.equipar) + "|" + Limpo(bonus.ataque) + "|" + Num(bonus.bloqueio) + "|" + Num(bonus.defesa) + "|" + Num(bonus.aparar) + "|" + Limpo(bonus.parada) + "|" + Num(bonus.adrenalina) + "|" + Num(bonus.vigorCasa) + "|" + Limpo(bonus.projeteis) + "|" + Limpo(bonus.funcoes) + "|" + Limpo(bonus.modificadores) + "|" + Limpo(bonus.fatia);
        }

        static string Num(float valor)
        {
            return valor.ToString(CultureInfo.InvariantCulture);
        }

        static string Limpo(string texto)
        {
            if (texto == null)
                return "";
            return texto;
        }

        public static Bonus LerGravado(ItemDrop.ItemData item)
        {
            Bonus bonus = new Bonus();
            if (item == null || item.m_customData == null)
                return bonus;
            string texto;
            if (!item.m_customData.TryGetValue(Chave, out texto) || texto == null)
                return bonus;
            string[] partes = texto.Split('|');
            if (partes.Length < 8)
                return bonus;
            bonus.fogo = Numero(partes[0]);
            bonus.gelo = Numero(partes[1]);
            bonus.raio = Numero(partes[2]);
            bonus.veneno = Numero(partes[3]);
            bonus.espirito = Numero(partes[4]);
            bonus.resistencias = partes[5];
            bonus.equipar = partes[6];
            bonus.ataque = partes[7];
            if (partes.Length >= 12)
            {
                bonus.bloqueio = Numero(partes[8]);
                bonus.defesa = Numero(partes[9]);
                bonus.aparar = Numero(partes[10]);
                bonus.parada = partes[11];
            }
            if (partes.Length >= 13)
                bonus.adrenalina = Numero(partes[12]);
            if (partes.Length >= 14)
                bonus.vigorCasa = Numero(partes[13]);
            if (partes.Length >= 16)
            {
                bonus.projeteis = partes[14];
                bonus.funcoes = partes[15];
            }
            if (partes.Length >= 17)
                bonus.modificadores = partes[16];
            if (partes.Length >= 18)
                bonus.fatia = partes[17];
            return bonus;
        }

        static string ModificadoresDoItem(ItemDrop.ItemData item)
        {
            float[] v = new float[12];
            if (item == null || item.m_shared == null)
                return "";
            ItemDrop.ItemData.SharedData s = item.m_shared;
            v[0] = s.m_movementModifier;
            v[1] = 0f;
            v[2] = s.m_heatResistanceModifier;
            v[3] = s.m_jumpStaminaModifier;
            v[4] = s.m_attackStaminaModifier;
            v[5] = s.m_blockStaminaModifier;
            v[6] = s.m_dodgeStaminaModifier;
            v[7] = s.m_swimStaminaModifier;
            v[8] = s.m_sneakStaminaModifier;
            v[9] = s.m_runStaminaModifier;
            v[10] = s.m_maxAdrenaline;
            v[11] = s.m_eitrRegenModifier;
            return TextoMod(v);
        }

        static string SomarMod(string a, string b)
        {
            float[] x = LerMod(a);
            float[] y = LerMod(b);
            for (int i = 0; i < x.Length; i++)
                x[i] = x[i] + y[i];
            return TextoMod(x);
        }

        static float[] LerMod(string texto)
        {
            float[] v = new float[12];
            if (texto == null || texto == "")
                return v;
            string[] partes = texto.Split(',');
            for (int i = 0; i < partes.Length && i < v.Length; i++)
            {
                float n;
                if (float.TryParse(partes[i], NumberStyles.Float, CultureInfo.InvariantCulture, out n))
                    v[i] = n;
            }
            return v;
        }

        static string TextoMod(float[] v)
        {
            bool tem = false;
            for (int i = 0; i < v.Length; i++)
            {
                if (v[i] > 0.0001f || v[i] < -0.0001f)
                    tem = true;
            }
            if (!tem)
                return "";
            string saida = Num(v[0]);
            for (int i = 1; i < v.Length; i++)
                saida = saida + "," + Num(v[i]);
            return saida;
        }

        static void SomarModEquipado(Player jogador, float[] destino, int tamanho)
        {
            if (jogador == null || jogador.GetInventory() == null || destino == null)
                return;
            List<ItemDrop.ItemData> equipados = jogador.GetInventory().GetEquippedItems();
            for (int i = 0; i < equipados.Count; i++)
            {
                float[] extra = LerMod(LerGravado(equipados[i]).modificadores);
                int n = extra.Length;
                if (n > tamanho)
                    n = tamanho;
                if (n > destino.Length)
                    n = destino.Length;
                for (int j = 0; j < n; j++)
                {
                    if (j == 1)
                        continue;
                    destino[j] = destino[j] + extra[j];
                }
            }
        }

        static float Numero(string texto)
        {
            float valor;
            if (float.TryParse(texto, NumberStyles.Float, CultureInfo.InvariantCulture, out valor))
                return valor;
            return 0f;
        }

        static string TextoPassa(ItemDrop.ItemData item)
        {
            Bonus bonus = LerDoItem(item);
            if (!bonus.Tem())
                return "Nada pra passar.";
            return "Passa: " + bonus.Texto();
        }

        static FieldInfo campoHashEfeito;

        static FieldInfo CampoHashEfeito()
        {
            if (campoHashEfeito == null)
                campoHashEfeito = typeof(StatusEffect).GetField("m_nameHash", BindingFlags.Instance | BindingFlags.NonPublic);
            return campoHashEfeito;
        }

        static int HashHabilidade(string nome)
        {
            int h = 23;
            string texto = "yuri.hab." + nome;
            for (int i = 0; i < texto.Length; i++)
                h = unchecked(h * 31 + texto[i]);
            if (h == 0)
                h = 1;
            return h;
        }

        static string IdEfeito(StatusEffect efeito)
        {
            if (efeito == null)
                return "";
            if (efeito.m_name != null && efeito.m_name != "")
                return efeito.m_name;
            if (efeito.name != null)
                return efeito.name;
            return "";
        }

        static StatusEffect AcharEfeitoNoItem(string nome)
        {
            if (nome == null || nome == "" || ObjectDB.instance == null || ObjectDB.instance.m_items == null)
                return null;
            List<GameObject> lista = ObjectDB.instance.m_items;
            for (int i = 0; i < lista.Count; i++)
            {
                if (lista[i] == null)
                    continue;
                ItemDrop drop = lista[i].GetComponent<ItemDrop>();
                if (drop == null || drop.m_itemData == null || drop.m_itemData.m_shared == null)
                    continue;
                if (EfeitoEh(drop.m_itemData.m_shared.m_equipStatusEffect, nome))
                    return drop.m_itemData.m_shared.m_equipStatusEffect;
                if (EfeitoEh(drop.m_itemData.m_shared.m_setStatusEffect, nome))
                    return drop.m_itemData.m_shared.m_setStatusEffect;
            }
            return null;
        }

        static StatusEffect AcharQualquer(string nome)
        {
            StatusEffect efeito = AcharEfeito(nome);
            if (efeito != null)
                return efeito;
            return AcharEfeitoNoItem(nome);
        }

        static void LigarHabilidade(SEMan mana, StatusEffect efeito, string id)
        {
            int hash = HashHabilidade(id);
            if (mana.GetStatusEffect(hash) != null)
                return;
            FieldInfo campo = CampoHashEfeito();
            if (campo == null)
                return;
            int antigo = (int)campo.GetValue(efeito);
            campo.SetValue(efeito, hash);
            try
            {
                mana.AddStatusEffect(efeito, false, 1, 0f, 0);
            }
            finally
            {
                campo.SetValue(efeito, antigo);
            }
        }

        static void ManterEfeitos(Player jogador)
        {
            List<string> quer = new List<string>();
            List<ItemDrop.ItemData> equipados = jogador.GetInventory().GetEquippedItems();
            for (int i = 0; i < equipados.Count; i++)
            {
                Bonus bonus = LerGravado(equipados[i]);
                AdicionarNomes(quer, bonus.equipar);
            }
            SEMan mana = jogador.GetSEMan();
            if (mana == null)
                return;
            List<string> habilidades = new List<string>();
            List<string> efeitosNormais = new List<string>();
            for (int i = 0; i < quer.Count; i++)
            {
                StatusEffect efeito = AcharQualquer(quer[i]);
                if (efeito is SE_Stats)
                {
                    string id = IdEfeito(efeito);
                    if (id != "" && !habilidades.Contains(id))
                        habilidades.Add(id);
                    continue;
                }
                if (!efeitosNormais.Contains(quer[i]))
                    efeitosNormais.Add(quer[i]);
            }
            for (int i = EfeitosLigados.Count - 1; i >= 0; i--)
            {
                string token = EfeitosLigados[i];
                if (token.StartsWith("h:"))
                {
                    string id = token.Substring(2);
                    if (habilidades.Contains(id))
                        continue;
                    int hash = HashHabilidade(id);
                    if (mana.GetStatusEffect(hash) != null)
                        mana.RemoveStatusEffect(hash, true);
                    EfeitosLigados.RemoveAt(i);
                    continue;
                }
                if (efeitosNormais.Contains(token))
                    continue;
                if (EfeitoNativo(jogador, token))
                    continue;
                StatusEffect velho = AcharEfeito(token);
                if (velho != null && !(velho is SE_Stats))
                    mana.RemoveStatusEffect(velho, true);
                EfeitosLigados.RemoveAt(i);
            }
            for (int i = 0; i < efeitosNormais.Count; i++)
            {
                StatusEffect efeito = AcharEfeito(efeitosNormais[i]);
                if (efeito == null || efeito is SE_Stats)
                    continue;
                if (!mana.HaveStatusEffect(efeito))
                    mana.AddStatusEffect(efeito, false, 1, 0f, 0);
                if (!EfeitosLigados.Contains(efeitosNormais[i]))
                    EfeitosLigados.Add(efeitosNormais[i]);
            }
            for (int i = 0; i < habilidades.Count; i++)
            {
                StatusEffect efeito = AcharQualquer(habilidades[i]);
                if (!(efeito is SE_Stats))
                    continue;
                LigarHabilidade(mana, efeito, habilidades[i]);
                string token = "h:" + habilidades[i];
                if (!EfeitosLigados.Contains(token))
                    EfeitosLigados.Add(token);
            }
        }

        [HarmonyPatch(typeof(Player), "UpdateModifiers")]
        static class PoderDoBerloque
        {
            static void Postfix(Player __instance, float[] ___m_equipmentModifierValues)
            {
                if (Inst == null || !Inst.Ligado.Value || __instance != Player.m_localPlayer || ___m_equipmentModifierValues == null)
                    return;
                SomarModEquipado(__instance, ___m_equipmentModifierValues, 11);
            }
        }

        [HarmonyPatch(typeof(Player), "GetEquipmentEitrRegenModifier")]
        static class EitrDoBerloque
        {
            static void Postfix(Player __instance, ref float __result)
            {
                if (Inst == null || !Inst.Ligado.Value || __instance != Player.m_localPlayer)
                    return;
                float[] extra = new float[12];
                SomarModEquipado(__instance, extra, 12);
                __result += extra[11];
            }
        }

        static bool EfeitoNativo(Player jogador, string nome)
        {
            if (jogador == null || jogador.GetInventory() == null || nome == null || nome == "")
                return false;
            List<ItemDrop.ItemData> equipados = jogador.GetInventory().GetEquippedItems();
            for (int i = 0; i < equipados.Count; i++)
            {
                ItemDrop.ItemData item = equipados[i];
                if (item == null || item.m_shared == null)
                    continue;
                if (EfeitoEh(item.m_shared.m_equipStatusEffect, nome))
                    return true;
                if (EfeitoEh(item.m_shared.m_setStatusEffect, nome))
                    return true;
            }
            return false;
        }

        static bool EfeitoEh(StatusEffect efeito, string nome)
        {
            if (efeito == null || nome == null || nome == "")
                return false;
            if (efeito.m_name == nome)
                return true;
            if (efeito.name == nome)
                return true;
            return false;
        }

        static string NomeRes(string res)
        {
            string texto = "";
            string[] partes = res.Split(',');
            for (int i = 0; i < partes.Length; i++)
            {
                string[] kv = partes[i].Split('=');
                if (kv.Length != 2 || kv[0] == "")
                    continue;
                string nome = kv[0];
                if (nome == "Pierce")
                    nome = "perfuração";
                else if (nome == "Slash")
                    nome = "corte";
                else if (nome == "Blunt")
                    nome = "contusão";
                else if (nome == "Fire")
                    nome = "fogo";
                else if (nome == "Frost")
                    nome = "gelo";
                else if (nome == "Lightning")
                    nome = "raio";
                else if (nome == "Poison")
                    nome = "veneno";
                else if (nome == "Spirit")
                    nome = "espírito";
                if (texto != "")
                    texto = texto + ", ";
                texto = texto + nome;
            }
            if (texto == "")
                return "resistência";
            return "resistência a " + texto;
        }

        static string NomeEfeito(StatusEffect efeito)
        {
            if (efeito == null)
                return "";
            string chave = efeito.m_name == null ? "" : efeito.m_name;
            string arquivo = efeito.name == null ? "" : efeito.name;
            if (chave != "" && arquivo != "" && chave != arquivo)
                return chave + "," + arquivo;
            if (chave != "")
                return chave;
            return arquivo;
        }

        static string JuntarNomes(string a, string b)
        {
            return Acrescentar(a, b);
        }

        static string Acrescentar(string lista, string nomes)
        {
            string saida = lista == null ? "" : lista;
            if (nomes == null || nomes == "")
                return saida;
            string[] partes = nomes.Split(',');
            for (int i = 0; i < partes.Length; i++)
            {
                string nome = partes[i];
                if (nome == "" || ContemNome(saida, nome))
                    continue;
                if (saida != "")
                    saida = saida + ",";
                saida = saida + nome;
            }
            return saida;
        }

        static bool ContemNome(string lista, string nome)
        {
            if (lista == null || lista == "")
                return false;
            string[] partes = lista.Split(',');
            for (int i = 0; i < partes.Length; i++)
            {
                if (partes[i] == nome)
                    return true;
            }
            return false;
        }

        static void AdicionarNomes(List<string> quer, string nomes)
        {
            if (nomes == null || nomes == "")
                return;
            string[] partes = nomes.Split(',');
            for (int i = 0; i < partes.Length; i++)
            {
                if (partes[i] != "" && !quer.Contains(partes[i]))
                    quer.Add(partes[i]);
            }
        }

        static string JuntarTexto(string texto, string pedaco)
        {
            if (pedaco == null || pedaco == "")
                return texto;
            string[] novos = pedaco.Split(',');
            for (int i = 0; i < novos.Length; i++)
            {
                string parte = novos[i].Trim();
                if (parte == "")
                    continue;
                if (texto == null || texto == "")
                {
                    texto = parte;
                    continue;
                }
                if (JaTemFrase(texto, parte))
                    continue;
                texto = texto + ", " + parte;
            }
            if (texto == null)
                return "";
            return texto;
        }

        static bool JaTemFrase(string texto, string parte)
        {
            string[] ja = texto.Split(',');
            for (int i = 0; i < ja.Length; i++)
            {
                if (ja[i].Trim() == parte)
                    return true;
            }
            return false;
        }

        static string NomeSkillTipo(Skills.SkillType tipo)
        {
            if ((int)tipo == 0)
                return "";
            if ((int)tipo == 999)
                return "todas";
            string n = tipo.ToString();
            if (n == "Bows")
                return "arcos";
            if (n == "Spears")
                return "lanças";
            if (n == "Dodge")
                return "esquiva";
            if (n == "ElementalMagic")
                return "magia elemental";
            if (n == "BloodMagic")
                return "magia de sangue";
            if (n == "Clubs")
                return "maças";
            if (n == "Swords")
                return "espadas";
            if (n == "Axes")
                return "machados";
            if (n == "Knives")
                return "facas";
            if (n == "Polearms")
                return "hastas";
            if (n == "Blocking")
                return "bloqueio";
            if (n == "Crossbows")
                return "bestas";
            if (n == "Unarmed")
                return "desarmado";
            if (n == "Run")
                return "corrida";
            if (n == "Swim")
                return "natação";
            if (n == "Jump")
                return "pulo";
            if (n == "Sneak")
                return "furtividade";
            return n;
        }

        static string NomeSkill(Skills.SkillType tipo, float mod)
        {
            if (mod > -0.01f && mod < 0.01f)
                return "";
            string nome = NomeSkillTipo(tipo);
            if (nome == "")
                return "";
            return "habilidade de " + nome;
        }

        static string PedaçoDano(float valor, string nome)
        {
            if (valor > -0.01f && valor < 0.01f)
                return "";
            return "dano de " + nome;
        }

        static string DescreverHabilidade(SE_Stats stats)
        {
            if (stats == null)
                return "";
            string texto = "";
            texto = JuntarTexto(texto, NomeSkill(stats.m_skillLevel, stats.m_skillLevelModifier));
            texto = JuntarTexto(texto, NomeSkill(stats.m_skillLevel2, stats.m_skillLevelModifier2));
            texto = JuntarTexto(texto, NomeSkill(stats.m_raiseSkill, stats.m_raiseSkillModifier));
            if (stats.m_damageModifier > 0.001f || stats.m_damageModifier < -0.001f)
            {
                string qual = NomeSkillTipo(stats.m_modifyAttackSkill);
                if (qual == "")
                    qual = "ataque";
                texto = JuntarTexto(texto, "dano de " + qual);
            }
            HitData.DamageTypes dano = stats.m_percentigeDamageModifiers;
            texto = JuntarTexto(texto, PedaçoDano(dano.m_blunt, "contusão"));
            texto = JuntarTexto(texto, PedaçoDano(dano.m_slash, "corte"));
            texto = JuntarTexto(texto, PedaçoDano(dano.m_pierce, "perfuração"));
            texto = JuntarTexto(texto, PedaçoDano(dano.m_fire, "fogo"));
            texto = JuntarTexto(texto, PedaçoDano(dano.m_frost, "gelo"));
            texto = JuntarTexto(texto, PedaçoDano(dano.m_lightning, "raio"));
            texto = JuntarTexto(texto, PedaçoDano(dano.m_poison, "veneno"));
            texto = JuntarTexto(texto, PedaçoDano(dano.m_spirit, "espírito"));
            if (stats.m_addArmor > 0.01f || stats.m_armorMultiplier > 0.001f)
                texto = JuntarTexto(texto, "armadura");
            if (stats.m_healthRegenMultiplier > 1.01f)
                texto = JuntarTexto(texto, "regeneração de vida");
            if (stats.m_staminaRegenMultiplier > 1.01f)
                texto = JuntarTexto(texto, "regeneração de vigor");
            if (stats.m_eitrRegenMultiplier > 1.01f)
                texto = JuntarTexto(texto, "regeneração de eitr");
            if (stats.m_healthUpFront > 0.01f || stats.m_healthOverTime > 0.01f)
                texto = JuntarTexto(texto, "rajada de vida");
            if (stats.m_staminaUpFront > 0.01f || stats.m_staminaOverTime > 0.01f)
                texto = JuntarTexto(texto, "rajada de vigor");
            if (stats.m_eitrUpFront > 0.01f || stats.m_eitrOverTime > 0.01f)
                texto = JuntarTexto(texto, "rajada de eitr");
            if (stats.m_speedModifier > 0.001f)
                texto = JuntarTexto(texto, "corrida");
            if (stats.m_swimSpeedModifier > 0.001f)
                texto = JuntarTexto(texto, "nado");
            if (stats.m_runStaminaUseModifier < -0.001f || stats.m_attackStaminaUseModifier < -0.001f || stats.m_blockStaminaUseModifier < -0.001f || stats.m_dodgeStaminaUseModifier < -0.001f || stats.m_swimStaminaUseModifier < -0.001f || stats.m_jumpStaminaUseModifier < -0.001f || stats.m_sneakStaminaUseModifier < -0.001f)
                texto = JuntarTexto(texto, "menos vigor");
            if (stats.m_mods != null)
            {
                for (int i = 0; i < stats.m_mods.Count; i++)
                {
                    HitData.DamageModPair par = stats.m_mods[i];
                    if (Forca(par.m_modifier) >= 3)
                        texto = JuntarTexto(texto, "resistência a " + NomeTipoDano(par.m_type));
                }
            }
            return texto;
        }

        static string NomeTipoDano(HitData.DamageType tipo)
        {
            if (tipo == HitData.DamageType.Blunt)
                return "contusão";
            if (tipo == HitData.DamageType.Slash)
                return "corte";
            if (tipo == HitData.DamageType.Pierce)
                return "perfuração";
            if (tipo == HitData.DamageType.Fire)
                return "fogo";
            if (tipo == HitData.DamageType.Frost)
                return "gelo";
            if (tipo == HitData.DamageType.Lightning)
                return "raio";
            if (tipo == HitData.DamageType.Poison)
                return "veneno";
            if (tipo == HitData.DamageType.Spirit)
                return "espírito";
            return tipo.ToString();
        }

        static string DescreverEfeitos(string nomes)
        {
            bool furto = false;
            bool outro = false;
            string hab = "";
            List<string> vistos = new List<string>();
            string[] partes = nomes.Split(',');
            for (int i = 0; i < partes.Length; i++)
            {
                if (partes[i] == "")
                    continue;
                StatusEffect efeito = AcharQualquer(partes[i]);
                if (efeito is SE_Stats)
                {
                    string id = IdEfeito(efeito);
                    if (id != "" && !vistos.Contains(id))
                    {
                        vistos.Add(id);
                        hab = JuntarTexto(hab, DescreverHabilidade((SE_Stats)efeito));
                    }
                    continue;
                }
                if (EhFurtividade(partes[i]))
                    furto = true;
                else
                    outro = true;
            }
            string texto = hab;
            if (furto)
                texto = JuntarTexto(texto, "furtividade");
            if (outro)
                texto = JuntarTexto(texto, "efeito herdado");
            if (texto == "")
                texto = "habilidade do berloque";
            return texto;
        }

        static bool EhFurtividade(string nome)
        {
            string baixo = nome.ToLower();
            if (baixo.IndexOf("sneak") >= 0 || baixo.IndexOf("troll") >= 0 || baixo.IndexOf("stealth") >= 0 || baixo.IndexOf("furt") >= 0)
                return true;
            StatusEffect efeito = AcharEfeito(nome);
            SE_Stats stats = efeito as SE_Stats;
            if (stats == null)
                return false;
            if (stats.m_stealthModifier > 0.01f)
                return true;
            if (stats.m_skillLevel == Skills.SkillType.Sneak || stats.m_skillLevel2 == Skills.SkillType.Sneak)
                return true;
            return false;
        }

        public static StatusEffect AcharEfeito(string nome)
        {
            if (nome == null || nome == "" || ObjectDB.instance == null || ObjectDB.instance.m_StatusEffects == null)
                return null;
            List<StatusEffect> lista = ObjectDB.instance.m_StatusEffects;
            for (int i = 0; i < lista.Count; i++)
            {
                StatusEffect efeito = lista[i];
                if (efeito == null)
                    continue;
                if (efeito.m_name == nome)
                    return efeito;
                if (efeito.name == nome)
                    return efeito;
            }
            return null;
        }

        public static void AplicarDano(ref HitData.DamageTypes dano, Bonus bonus)
        {
            if (bonus.fogo > dano.m_fire)
                dano.m_fire = bonus.fogo;
            if (bonus.gelo > dano.m_frost)
                dano.m_frost = bonus.gelo;
            if (bonus.raio > dano.m_lightning)
                dano.m_lightning = bonus.raio;
            if (bonus.veneno > dano.m_poison)
                dano.m_poison = bonus.veneno;
            if (bonus.espirito > dano.m_spirit)
                dano.m_spirit = bonus.espirito;
        }

        public static void AplicarRes(ref HitData.DamageModifiers mods, string res)
        {
            if (res == null || res == "")
                return;
            string[] partes = res.Split(',');
            for (int i = 0; i < partes.Length; i++)
            {
                string[] kv = partes[i].Split('=');
                if (kv.Length != 2)
                    continue;
                try
                {
                    HitData.DamageType tipo = (HitData.DamageType)Enum.Parse(typeof(HitData.DamageType), kv[0]);
                    HitData.DamageModifier mod = (HitData.DamageModifier)Enum.Parse(typeof(HitData.DamageModifier), kv[1]);
                    if (Forca(mod) > Forca(LerMod(mods, tipo)))
                        EscreverMod(ref mods, tipo, mod);
                }
                catch
                {
                }
            }
        }

        static HitData.DamageModifier LerMod(HitData.DamageModifiers mods, HitData.DamageType tipo)
        {
            if (tipo == HitData.DamageType.Blunt)
                return mods.m_blunt;
            if (tipo == HitData.DamageType.Slash)
                return mods.m_slash;
            if (tipo == HitData.DamageType.Pierce)
                return mods.m_pierce;
            if (tipo == HitData.DamageType.Chop)
                return mods.m_chop;
            if (tipo == HitData.DamageType.Pickaxe)
                return mods.m_pickaxe;
            if (tipo == HitData.DamageType.Fire)
                return mods.m_fire;
            if (tipo == HitData.DamageType.Frost)
                return mods.m_frost;
            if (tipo == HitData.DamageType.Lightning)
                return mods.m_lightning;
            if (tipo == HitData.DamageType.Poison)
                return mods.m_poison;
            if (tipo == HitData.DamageType.Spirit)
                return mods.m_spirit;
            return HitData.DamageModifier.Normal;
        }

        static void EscreverMod(ref HitData.DamageModifiers mods, HitData.DamageType tipo, HitData.DamageModifier mod)
        {
            if (tipo == HitData.DamageType.Blunt)
                mods.m_blunt = mod;
            else if (tipo == HitData.DamageType.Slash)
                mods.m_slash = mod;
            else if (tipo == HitData.DamageType.Pierce)
                mods.m_pierce = mod;
            else if (tipo == HitData.DamageType.Chop)
                mods.m_chop = mod;
            else if (tipo == HitData.DamageType.Pickaxe)
                mods.m_pickaxe = mod;
            else if (tipo == HitData.DamageType.Fire)
                mods.m_fire = mod;
            else if (tipo == HitData.DamageType.Frost)
                mods.m_frost = mod;
            else if (tipo == HitData.DamageType.Lightning)
                mods.m_lightning = mod;
            else if (tipo == HitData.DamageType.Poison)
                mods.m_poison = mod;
            else if (tipo == HitData.DamageType.Spirit)
                mods.m_spirit = mod;
        }

        public class Bonus
        {
            public float fogo;
            public float gelo;
            public float raio;
            public float veneno;
            public float espirito;
            public string resistencias;
            public string equipar;
            public string ataque;
            public float bloqueio;
            public float defesa;
            public float aparar;
            public float adrenalina;
            public string parada;
            public float vigorCasa;
            public string projeteis;
            public string funcoes;
            public string modificadores;
            public string fatia;

            public bool Tem()
            {
                if (fogo > 0.1f || gelo > 0.1f || raio > 0.1f || veneno > 0.1f || espirito > 0.1f)
                    return true;
                if (bloqueio > 0.1f || defesa > 0.1f || aparar > 0.01f || adrenalina > 0.1f)
                    return true;
                if (resistencias != null && resistencias != "")
                    return true;
                if (equipar != null && equipar != "")
                    return true;
                if (ataque != null && ataque != "")
                    return true;
                if (parada != null && parada != "")
                    return true;
                if (vigorCasa < -0.001f)
                    return true;
                if (projeteis != null && projeteis != "")
                    return true;
                if (funcoes != null && funcoes != "")
                    return true;
                if (modificadores != null && modificadores != "")
                    return true;
                if (fatia != null && fatia != "")
                    return true;
                return false;
            }

            public string Texto()
            {
                string texto = "";
                if (espirito > 0.1f)
                    texto = Somar(texto, "espírito " + ((int)espirito).ToString());
                if (fogo > 0.1f)
                    texto = Somar(texto, "fogo " + ((int)fogo).ToString());
                if (gelo > 0.1f)
                    texto = Somar(texto, "gelo " + ((int)gelo).ToString());
                if (raio > 0.1f)
                    texto = Somar(texto, "raio " + ((int)raio).ToString());
                if (veneno > 0.1f)
                    texto = Somar(texto, "veneno " + ((int)veneno).ToString());
                if (bloqueio > 0.1f)
                    texto = Somar(texto, "defesa " + ((int)bloqueio).ToString());
                if (aparar > 1.05f)
                    texto = Somar(texto, "aparar");
                if (adrenalina > 0.1f)
                    texto = Somar(texto, "adrenalina " + ((int)adrenalina).ToString());
                if (vigorCasa < -0.001f)
                    texto = Somar(texto, "vigor em casa " + ((int)(vigorCasa * 100f)).ToString() + "%");
                if (projeteis != null && projeteis != "")
                    texto = Somar(texto, "tiros");
                if (funcoes != null && funcoes != "")
                    texto = Somar(texto, "ferramenta");
                if (modificadores != null && modificadores != "")
                    texto = Somar(texto, "poder do berloque");
                string numeros = DescreverFatia(fatia);
                if (numeros != "")
                    texto = Somar(texto, numeros);
                if (resistencias != null && resistencias != "")
                    texto = Somar(texto, NomeRes(resistencias));
                if (equipar != null && equipar != "")
                    texto = Somar(texto, DescreverEfeitos(equipar));
                if (ataque != null && ataque != "")
                    texto = Somar(texto, "efeito de ataque");
                return texto;
            }

            static string Somar(string texto, string pedaco)
            {
                if (texto == "")
                    return pedaco;
                return texto + ", " + pedaco;
            }
        }

        [HarmonyPatch(typeof(ItemDrop.ItemData), "GetDamage", new System.Type[] { typeof(int), typeof(float) })]
        static class AoDano
        {
            static void Postfix(ItemDrop.ItemData __instance, ref HitData.DamageTypes __result)
            {
                if (Inst == null || !Inst.Ligado.Value)
                    return;
                Bonus bonus = LerGravado(__instance);
                AplicarDano(ref __result, bonus);
                SomarDano(ref __result, bonus.fatia);
            }
        }

        [HarmonyPatch(typeof(ItemDrop.ItemData), "GetArmor", new System.Type[] { typeof(int), typeof(float) })]
        static class AoArmadura
        {
            static void Postfix(ItemDrop.ItemData __instance, ref float __result)
            {
                if (medindo || Inst == null || !Inst.Ligado.Value)
                    return;
                __result += Parte(LerGravado(__instance).fatia, 10);
            }
        }

        [HarmonyPatch(typeof(ItemDrop.ItemData), "GetBaseBlockPower", new System.Type[] { typeof(int) })]
        static class AoBloqueio
        {
            static void Postfix(ItemDrop.ItemData __instance, ref float __result)
            {
                if (Inst == null || !Inst.Ligado.Value)
                    return;
                Bonus bonus = LerGravado(__instance);
                if (bonus.bloqueio > __result)
                    __result = bonus.bloqueio;
                if (!medindo)
                    __result += Parte(bonus.fatia, 11);
            }
        }

        [HarmonyPatch(typeof(ItemDrop.ItemData), "GetDeflectionForce", new System.Type[] { typeof(int) })]
        static class AoDefesa
        {
            static void Postfix(ItemDrop.ItemData __instance, ref float __result)
            {
                if (Inst == null || !Inst.Ligado.Value)
                    return;
                Bonus bonus = LerGravado(__instance);
                if (bonus.defesa > __result)
                    __result = bonus.defesa;
                if (!medindo)
                    __result += Parte(bonus.fatia, 12);
            }
        }

        [HarmonyPatch(typeof(Humanoid), "BlockAttack")]
        static class AoAparar
        {
            static void Prefix(Humanoid __instance, ItemDrop.ItemData ___m_leftItem, ItemDrop.ItemData ___m_rightItem)
            {
                TrocaParada.Entrar(__instance, ___m_leftItem, ___m_rightItem);
            }

            static void Postfix()
            {
                TrocaParada.Sair();
            }
        }

        static class TrocaParada
        {
            static int profundidade;
            static ItemDrop.ItemData itemA;
            static ItemDrop.ItemData itemB;
            static float paradaA;
            static float paradaB;
            static float adrenalinaA;
            static float adrenalinaB;
            static StatusEffect efeitoA;
            static StatusEffect efeitoB;
            static bool mexeuA;
            static bool mexeuB;
            static int extrasA;
            static int extrasB;

            public static void Entrar(Humanoid quem, ItemDrop.ItemData esquerda, ItemDrop.ItemData direita)
            {
                if (profundidade == 0)
                    Preparar(quem, esquerda, direita);
                profundidade = profundidade + 1;
            }

            public static void Sair()
            {
                profundidade = profundidade - 1;
                if (profundidade > 0)
                    return;
                profundidade = 0;
                Restaurar(itemA, paradaA, adrenalinaA, efeitoA, mexeuA, extrasA);
                Restaurar(itemB, paradaB, adrenalinaB, efeitoB, mexeuB, extrasB);
                itemA = null;
                itemB = null;
                mexeuA = false;
                mexeuB = false;
                extrasA = 0;
                extrasB = 0;
            }

            static void Restaurar(ItemDrop.ItemData item, float parada, float adrenalina, StatusEffect efeito, bool mexeu, int extras)
            {
                if (item != null && item.m_shared != null && item.m_shared.m_damageModifiers != null)
                {
                    while (extras > 0 && item.m_shared.m_damageModifiers.Count > 0)
                    {
                        item.m_shared.m_damageModifiers.RemoveAt(item.m_shared.m_damageModifiers.Count - 1);
                        extras = extras - 1;
                    }
                }
                if (!mexeu || item == null || item.m_shared == null)
                    return;
                item.m_shared.m_timedBlockBonus = parada;
                item.m_shared.m_perfectBlockAdrenaline = adrenalina;
                item.m_shared.m_perfectBlockStatusEffect = efeito;
            }

            static void Preparar(Humanoid quem, ItemDrop.ItemData esquerda, ItemDrop.ItemData direita)
            {
                mexeuA = false;
                mexeuB = false;
                itemA = null;
                itemB = null;
                if (Inst == null || !Inst.Ligado.Value || quem != Player.m_localPlayer)
                    return;
                mexeuA = PrepararItem(esquerda, out itemA, out paradaA, out adrenalinaA, out efeitoA, out extrasA);
                mexeuB = PrepararItem(direita, out itemB, out paradaB, out adrenalinaB, out efeitoB, out extrasB);
            }

            static bool PrepararItem(ItemDrop.ItemData item, out ItemDrop.ItemData guardado, out float parada, out float adrenalina, out StatusEffect efeito, out int extras)
            {
                guardado = null;
                parada = 0f;
                adrenalina = 0f;
                efeito = null;
                extras = 0;
                if (item == null || item.m_shared == null)
                    return false;
                Bonus bonus = LerGravado(item);
                float originalParada = item.m_shared.m_timedBlockBonus;
                float originalAdrenalina = item.m_shared.m_perfectBlockAdrenaline;
                StatusEffect originalEfeito = item.m_shared.m_perfectBlockStatusEffect;
                bool mexeu = false;
                if (bonus.aparar > originalParada)
                {
                    item.m_shared.m_timedBlockBonus = bonus.aparar;
                    mexeu = true;
                }
                float fatiaParada = Parte(bonus.fatia, 14);
                if (fatiaParada > 0.001f)
                {
                    item.m_shared.m_timedBlockBonus = item.m_shared.m_timedBlockBonus + fatiaParada;
                    mexeu = true;
                }
                if (bonus.adrenalina > originalAdrenalina)
                {
                    item.m_shared.m_perfectBlockAdrenaline = bonus.adrenalina;
                    mexeu = true;
                }
                if (originalEfeito == null && bonus.parada != null && bonus.parada != "")
                {
                    string nome = bonus.parada.Split(',')[0];
                    StatusEffect novo = AcharEfeito(nome);
                    if (novo != null)
                    {
                        item.m_shared.m_perfectBlockStatusEffect = novo;
                        mexeu = true;
                    }
                }
                extras = InjetarRes(item, bonus.resistencias);
                if (extras > 0)
                    mexeu = true;
                if (!mexeu)
                    return false;
                guardado = item;
                parada = originalParada;
                adrenalina = originalAdrenalina;
                efeito = originalEfeito;
                return true;
            }

            static int InjetarRes(ItemDrop.ItemData item, string res)
            {
                if (item == null || item.m_shared == null || res == null || res == "")
                    return 0;
                if (item.m_shared.m_damageModifiers == null)
                    item.m_shared.m_damageModifiers = new List<HitData.DamageModPair>();
                int n = 0;
                string[] partes = res.Split(',');
                for (int i = 0; i < partes.Length; i++)
                {
                    string[] kv = partes[i].Split('=');
                    if (kv.Length != 2)
                        continue;
                    try
                    {
                        HitData.DamageType tipo = (HitData.DamageType)Enum.Parse(typeof(HitData.DamageType), kv[0]);
                        HitData.DamageModifier mod = (HitData.DamageModifier)Enum.Parse(typeof(HitData.DamageModifier), kv[1]);
                        if (Forca(mod) < 3)
                            continue;
                        if (Forca(mod) <= Forca(ModNaLista(item, tipo)))
                            continue;
                        HitData.DamageModPair par = new HitData.DamageModPair();
                        par.m_type = tipo;
                        par.m_modifier = mod;
                        item.m_shared.m_damageModifiers.Add(par);
                        n = n + 1;
                    }
                    catch
                    {
                    }
                }
                return n;
            }

            static HitData.DamageModifier ModNaLista(ItemDrop.ItemData item, HitData.DamageType tipo)
            {
                List<HitData.DamageModPair> lista = item.m_shared.m_damageModifiers;
                HitData.DamageModifier melhor = HitData.DamageModifier.Normal;
                for (int i = 0; i < lista.Count; i++)
                {
                    if (lista[i].m_type == tipo && Forca(lista[i].m_modifier) > Forca(melhor))
                        melhor = lista[i].m_modifier;
                }
                return melhor;
            }
        }

        [HarmonyPatch(typeof(Player), "GetEquipmentHomeItemModifier")]
        static class VigorDaCasa
        {
            static void Postfix(Player __instance, ref float __result)
            {
                if (Inst == null || !Inst.Ligado.Value || __instance == null || __instance.GetInventory() == null)
                    return;
                List<ItemDrop.ItemData> equipados = __instance.GetInventory().GetEquippedItems();
                float nativo = 0f;
                float gravado = 0f;
                for (int i = 0; i < equipados.Count; i++)
                {
                    ItemDrop.ItemData item = equipados[i];
                    if (item == null || item.m_shared == null)
                        continue;
                    nativo += item.m_shared.m_homeItemsStaminaModifier;
                    gravado = MaisUtil(gravado, LerGravado(item).vigorCasa);
                }
                if (gravado < -0.001f && gravado < nativo - 0.001f)
                    __result += gravado;
            }
        }

        [HarmonyPatch(typeof(Attack), "OnAttackTrigger")]
        static class RajadasDoCajado
        {
            static bool dentro;
            static float proximo;

            static void Postfix(Attack __instance, Humanoid ___m_character, ItemDrop.ItemData ___m_weapon)
            {
                if (dentro || Inst == null || !Inst.Ligado.Value || __instance == null)
                    return;
                if (___m_character != Player.m_localPlayer || ___m_weapon == null)
                    return;
                if (Time.time < proximo)
                    return;
                Bonus bonus = LerGravado(___m_weapon);
                if (bonus.projeteis == null || bonus.projeteis == "")
                    return;
                string atual = __instance.m_attackProjectile == null ? "" : __instance.m_attackProjectile.name;
                string[] nomes = bonus.projeteis.Split(',');
                dentro = true;
                proximo = Time.time + 0.6f;
                int extras = 0;
                try
                {
                    for (int i = 0; i < nomes.Length && extras < 5; i++)
                    {
                        string nome = nomes[i];
                        if (nome == null || nome == "")
                            continue;
                        Attack ataque;
                        ItemDrop.ItemData arma;
                        GameObject tiro = TiroDoCajado(nome, out ataque, out arma);
                        if (tiro == null || ataque == __instance || InvocaCriatura(ataque))
                            continue;
                        if (tiro.name == atual)
                            continue;
                        if (SoltarMagia(___m_character, ___m_weapon, arma, tiro, ataque))
                            extras++;
                    }
                }
                finally
                {
                    dentro = false;
                }
            }

            static bool SoltarMagia(Humanoid quem, ItemDrop.ItemData armaNaMao, ItemDrop.ItemData armaDoCajado, GameObject tiro, Attack ataque)
            {
                GameObject solto = null;
                try
                {
                    bool escudo = tiro.name != null && tiro.name.ToLowerInvariant().Contains("shield");
                    Vector3 dir = quem.transform.forward;
                    if (dir.sqrMagnitude < 0.01f)
                        dir = Vector3.forward;
                    dir.Normalize();
                    float frente = escudo ? 0.8f : 3.5f;
                    Vector3 origem = quem.transform.position + Vector3.up * 1.5f + dir * frente;
                    int quantidade = 1;
                    if (!escudo && ataque != null && ataque.m_projectiles > 1)
                    {
                        quantidade = ataque.m_projectiles;
                        if (quantidade > 4)
                            quantidade = 4;
                    }
                    float vel = 12f;
                    if (ataque != null)
                        vel = ataque.m_projectileVel;
                    if (escudo || vel < 0f)
                        vel = 0f;
                    else if (vel < 1f)
                        vel = 12f;
                    float ruido = 10f;
                    if (ataque != null && ataque.m_attackHitNoise > 0f)
                        ruido = ataque.m_attackHitNoise;
                    ItemDrop.ItemData fonte = armaDoCajado != null ? armaDoCajado : armaNaMao;
                    bool ok = false;
                    for (int n = 0; n < quantidade; n++)
                    {
                        float giro = 0f;
                        if (quantidade > 1)
                            giro = (n - (quantidade - 1) * 0.5f) * 7f;
                        Vector3 rumo = Quaternion.AngleAxis(giro, Vector3.up) * dir;
                        GameObject go = UnityEngine.Object.Instantiate(tiro, origem, Quaternion.LookRotation(rumo));
                        solto = go;
                        if (go.GetComponent<Character>() != null)
                        {
                            UnityEngine.Object.Destroy(go);
                            solto = null;
                            continue;
                        }
                        ImpedirCadeia(go, escudo);
                        IProjectile projetil = go.GetComponent<IProjectile>();
                        if (projetil == null)
                        {
                            UnityEngine.Object.Destroy(go);
                            solto = null;
                            continue;
                        }
                        projetil.Setup(quem, rumo * vel, ruido, GolpeDaMagia(quem, fonte, armaNaMao), armaNaMao, null);
                        ImpedirCadeia(go, escudo);
                        solto = null;
                        ok = true;
                    }
                    return ok;
                }
                catch (Exception)
                {
                    if (solto != null)
                        UnityEngine.Object.Destroy(solto);
                    if (Inst != null)
                        Inst.Logger.LogWarning("Herança bloqueou uma magia do cajado para o jogo não travar.");
                    return false;
                }
            }

            static HitData GolpeDaMagia(Humanoid quem, ItemDrop.ItemData fonte, ItemDrop.ItemData armaNaMao)
            {
                HitData golpe = new HitData();
                if (fonte != null && fonte.m_shared != null)
                {
                    golpe.m_damage.Add(fonte.GetDamage(), 1);
                    golpe.m_pushForce = fonte.m_shared.m_attackForce;
                    golpe.m_skill = fonte.m_shared.m_skillType;
                    golpe.m_blockable = fonte.m_shared.m_blockable;
                    golpe.m_dodgeable = fonte.m_shared.m_dodgeable;
                    int qualidade = fonte.m_quality;
                    if (armaNaMao != null && armaNaMao.m_quality > qualidade)
                        qualidade = armaNaMao.m_quality;
                    golpe.m_itemLevel = (short)qualidade;
                    golpe.m_skillLevel = quem.GetSkillLevel(fonte.m_shared.m_skillType);
                }
                golpe.SetAttacker(quem);
                golpe.m_hitType = HitData.HitType.PlayerHit;
                return golpe;
            }

            static void ImpedirCadeia(GameObject go, bool escudo)
            {
                if (go == null)
                    return;
                Projectile proj = go.GetComponent<Projectile>();
                if (proj != null)
                {
                    proj.m_hitOwner = false;
                    proj.m_doOwnerRaytest = false;
                    if (proj.m_spawnCount > 4)
                        proj.m_spawnCount = 4;
                    if (proj.m_randomSpawnOnHitCount > 4)
                        proj.m_randomSpawnOnHitCount = 4;
                    if (escudo)
                    {
                        if (proj.m_ttl <= 0f || proj.m_ttl > 30f)
                            proj.m_ttl = 20f;
                    }
                    else if (proj.m_ttl <= 0f || proj.m_ttl > 10f)
                    {
                        proj.m_ttl = 6f;
                    }
                    if (NasceEmCadeia(proj.m_spawnOnHit))
                    {
                        proj.m_spawnOnHit = null;
                        proj.m_spawnOnHitChance = 0f;
                        proj.m_spawnCount = 0;
                    }
                }
                DropProjectileOverDistance chuva = go.GetComponent<DropProjectileOverDistance>();
                if (chuva != null && chuva.m_distancePerProjectile <= 0f)
                    chuva.enabled = false;
                Aoe area = go.GetComponent<Aoe>();
                if (area != null)
                {
                    area.m_hitOwner = false;
                    area.m_damageSelf = 0f;
                }
            }

            static bool NasceEmCadeia(GameObject prefab)
            {
                if (prefab == null)
                    return false;
                if (prefab.GetComponent<Character>() != null)
                    return true;
                Projectile filho = prefab.GetComponent<Projectile>();
                if (filho == null)
                    return false;
                if (filho.m_spawnOnHit != null)
                    return true;
                if (filho.m_spawnCount > 4)
                    return true;
                if (filho.m_randomSpawnOnHitCount > 4)
                    return true;
                return false;
            }

            static bool InvocaCriatura(Attack ataque)
            {
                if (ataque == null)
                    return false;
                if (TemCriatura(ataque.m_spawnOnTrigger))
                    return true;
                if (TemCriatura(ataque.m_spawnOnHit))
                    return true;
                return false;
            }

            static bool TemCriatura(GameObject prefab)
            {
                if (prefab == null)
                    return false;
                return prefab.GetComponent<Character>() != null;
            }

            static GameObject TiroDoCajado(string nome, out Attack ataque, out ItemDrop.ItemData arma)
            {
                ataque = null;
                arma = null;
                if (nome.StartsWith("p:"))
                    nome = nome.Substring(2);
                if (nome.StartsWith("c:"))
                {
                    string prefabNome = nome.Substring(2);
                    GameObject prefab = null;
                    if (ObjectDB.instance != null)
                        prefab = ObjectDB.instance.GetItemPrefab(prefabNome);
                    if (prefab == null && ZNetScene.instance != null)
                        prefab = ZNetScene.instance.GetPrefab(prefabNome);
                    if (prefab == null)
                        return null;
                    ItemDrop drop = prefab.GetComponent<ItemDrop>();
                    if (drop == null || drop.m_itemData == null || drop.m_itemData.m_shared == null)
                        return null;
                    arma = drop.m_itemData;
                    ataque = arma.m_shared.m_attack;
                    if (ataque == null)
                        return null;
                    return ataque.m_attackProjectile;
                }
                if (ZNetScene.instance == null)
                    return null;
                return ZNetScene.instance.GetPrefab(nome);
            }
        }

        [HarmonyPatch(typeof(Projectile), "Setup")]
        static class MagiaSegura
        {
            static void Postfix(Projectile __instance, Character owner)
            {
                if (Inst == null || !Inst.Ligado.Value || __instance == null || owner != Player.m_localPlayer)
                    return;
                Humanoid humano = owner as Humanoid;
                if (humano == null)
                    return;
                ItemDrop.ItemData arma = humano.GetCurrentWeapon();
                if (arma == null)
                    return;
                Bonus bonus = LerGravado(arma);
                if (bonus.projeteis == null || bonus.projeteis == "")
                    return;
                bool escudo = __instance.name != null && __instance.name.ToLowerInvariant().Contains("shield");
                RajadasDoCajado_Impedir(__instance.gameObject, escudo);
            }

            static void RajadasDoCajado_Impedir(GameObject go, bool escudo)
            {
                Projectile proj = go.GetComponent<Projectile>();
                if (proj == null)
                    return;
                proj.m_hitOwner = false;
                proj.m_doOwnerRaytest = false;
                if (proj.m_spawnCount > 4)
                    proj.m_spawnCount = 4;
                if (proj.m_randomSpawnOnHitCount > 4)
                    proj.m_randomSpawnOnHitCount = 4;
                if (!escudo && (proj.m_ttl <= 0f || proj.m_ttl > 10f))
                    proj.m_ttl = 6f;
                if (proj.m_spawnOnHit != null && proj.m_spawnOnHit.GetComponent<Character>() != null)
                {
                    proj.m_spawnOnHit = null;
                    proj.m_spawnOnHitChance = 0f;
                    proj.m_spawnCount = 0;
                }
                else if (proj.m_spawnOnHit != null)
                {
                    Projectile filho = proj.m_spawnOnHit.GetComponent<Projectile>();
                    if (filho != null && (filho.m_spawnOnHit != null || filho.m_spawnCount > 4))
                    {
                        proj.m_spawnOnHit = null;
                        proj.m_spawnOnHitChance = 0f;
                        proj.m_spawnCount = 0;
                    }
                }
            }
        }

        [HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
        static class RajadaLimitada
        {
            static int guardado = -1;

            static void Prefix(Attack __instance, Humanoid ___m_character, ItemDrop.ItemData ___m_weapon)
            {
                guardado = -1;
                if (__instance == null || Inst == null || !Inst.Ligado.Value)
                    return;
                if (___m_character != Player.m_localPlayer || ___m_weapon == null)
                    return;
                Bonus bonus = LerGravado(___m_weapon);
                if (bonus.projeteis == null || bonus.projeteis == "")
                    return;
                if (__instance.m_projectiles > 4)
                {
                    guardado = __instance.m_projectiles;
                    __instance.m_projectiles = 4;
                }
                else if (__instance.m_projectiles < 1)
                {
                    guardado = __instance.m_projectiles;
                    __instance.m_projectiles = 1;
                }
            }

            static void Postfix(Attack __instance)
            {
                if (guardado >= 0 && __instance != null)
                    __instance.m_projectiles = guardado;
                guardado = -1;
            }
        }

        [HarmonyPatch(typeof(Aoe), "Setup")]
        static class AreaSegura
        {
            static void Prefix(Aoe __instance, Character owner)
            {
                if (__instance == null || owner != Player.m_localPlayer || Inst == null || !Inst.Ligado.Value)
                    return;
                ItemDrop.ItemData arma = Player.m_localPlayer.GetCurrentWeapon();
                if (arma == null)
                    return;
                Bonus bonus = LerGravado(arma);
                if (bonus.projeteis == null || bonus.projeteis == "")
                    return;
                __instance.m_hitOwner = false;
                __instance.m_damageSelf = 0f;
            }
        }

        [HarmonyPatch(typeof(Aoe), "ShouldHit")]
        static class AreaNaoAcertaDono
        {
            static void Postfix(Collider collider, ref bool __result, Character ___m_owner)
            {
                if (!__result || collider == null || ___m_owner != Player.m_localPlayer || Player.m_localPlayer == null)
                    return;
                if (Inst == null || !Inst.Ligado.Value)
                    return;
                Character alvo = collider.GetComponentInParent<Character>();
                if (alvo != Player.m_localPlayer)
                    return;
                ItemDrop.ItemData arma = Player.m_localPlayer.GetCurrentWeapon();
                if (arma == null)
                    return;
                Bonus bonus = LerGravado(arma);
                if (bonus.projeteis == null || bonus.projeteis == "")
                    return;
                __result = false;
            }
        }
        [HarmonyPatch(typeof(Inventory), "HaveItem", new System.Type[] { typeof(string), typeof(bool) })]
        static class ChaveHerdada
        {
            static void Postfix(Inventory __instance, string name, ref bool __result)
            {
                if (__result || Inst == null || !Inst.Ligado.Value || name == null || name == "" || __instance == null)
                    return;
                List<ItemDrop.ItemData> todos = __instance.GetAllItems();
                if (todos == null)
                    return;
                for (int i = 0; i < todos.Count; i++)
                {
                    ItemDrop.ItemData item = todos[i];
                    if (item == null)
                        continue;
                    Bonus bonus = LerGravado(item);
                    if (bonus.funcoes != null && ContemNome(bonus.funcoes, name))
                    {
                        __result = true;
                        return;
                    }
                }
            }
        }

        [HarmonyPatch(typeof(ItemDrop.ItemData), "AddBlockTooltip")]
        static class MostraAparo
        {
            static ItemDrop.ItemData item;
            static bool mexeuAparo;
            static bool mexeuAdrenalina;
            static float aparoAntes;
            static float adrenalinaAntes;

            static void Prefix(ItemDrop.ItemData __instance)
            {
                item = null;
                mexeuAparo = false;
                mexeuAdrenalina = false;
                if (Inst == null || !Inst.Ligado.Value || __instance == null || __instance.m_shared == null)
                    return;
                Bonus bonus = LerGravado(__instance);
                if (bonus.aparar > __instance.m_shared.m_timedBlockBonus)
                {
                    aparoAntes = __instance.m_shared.m_timedBlockBonus;
                    __instance.m_shared.m_timedBlockBonus = bonus.aparar;
                    mexeuAparo = true;
                    item = __instance;
                }
                if (bonus.adrenalina > __instance.m_shared.m_perfectBlockAdrenaline)
                {
                    adrenalinaAntes = __instance.m_shared.m_perfectBlockAdrenaline;
                    __instance.m_shared.m_perfectBlockAdrenaline = bonus.adrenalina;
                    mexeuAdrenalina = true;
                    item = __instance;
                }
                float fatiaParada = Parte(bonus.fatia, 14);
                if (fatiaParada > 0.001f)
                {
                    if (!mexeuAparo)
                    {
                        aparoAntes = __instance.m_shared.m_timedBlockBonus;
                        mexeuAparo = true;
                        item = __instance;
                    }
                    __instance.m_shared.m_timedBlockBonus = __instance.m_shared.m_timedBlockBonus + fatiaParada;
                }
            }

            static void Postfix()
            {
                if (item != null && item.m_shared != null)
                {
                    if (mexeuAparo)
                        item.m_shared.m_timedBlockBonus = aparoAntes;
                    if (mexeuAdrenalina)
                        item.m_shared.m_perfectBlockAdrenaline = adrenalinaAntes;
                }
                item = null;
                mexeuAparo = false;
                mexeuAdrenalina = false;
            }
        }

        [HarmonyPatch(typeof(ItemDrop.ItemData), "GetTooltip", new System.Type[] { typeof(int) })]
        static class AoDica
        {
            static void Postfix(ItemDrop.ItemData __instance, ref string __result)
            {
                if (Inst == null || !Inst.Ligado.Value)
                    return;
                Bonus bonus = LerGravado(__instance);
                if (!bonus.Tem())
                    return;
                __result = __result + "\nFundido: " + bonus.Texto();
            }
        }

        [HarmonyPatch(typeof(Character), "GetDamageModifiers")]
        static class AoResistencia
        {
            static void Postfix(Character __instance, ref HitData.DamageModifiers __result)
            {
                if (Inst == null || !Inst.Ligado.Value || __instance != Player.m_localPlayer)
                    return;
                List<ItemDrop.ItemData> equipados = Player.m_localPlayer.GetInventory().GetEquippedItems();
                for (int i = 0; i < equipados.Count; i++)
                {
                    if (Familia(equipados[i]) == 2)
                        continue;
                    Bonus bonus = LerGravado(equipados[i]);
                    AplicarRes(ref __result, bonus.resistencias);
                }
            }
        }

        [HarmonyPatch(typeof(Humanoid), "UpdateEquipmentStatusEffects")]
        static class AoEquipar
        {
            static void Postfix(Humanoid __instance)
            {
                if (Inst == null || __instance != Player.m_localPlayer)
                    return;
                ManterEfeitos(Player.m_localPlayer);
            }
        }

        [HarmonyPatch(typeof(Attack), "DoMeleeAttack")]
        static class GolpePerto
        {
            static void Prefix(Humanoid ___m_character)
            {
                TrocaEfeito.Entrar(___m_character);
            }

            static void Postfix()
            {
                TrocaEfeito.Sair();
            }
        }

        [HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
        static class GolpeLonge
        {
            static void Prefix(Humanoid ___m_character)
            {
                TrocaEfeito.Entrar(___m_character);
            }

            static void Postfix()
            {
                TrocaEfeito.Sair();
            }
        }

        static class TrocaEfeito
        {
            static int profundidade;
            static ItemDrop.ItemData item;
            static StatusEffect anterior;
            static ItemDrop.ItemData armaFacada;
            static float facadaAntes;
            static bool mexeuFacada;

            public static void Entrar(Humanoid quem)
            {
                if (profundidade == 0)
                    Preparar(quem);
                profundidade = profundidade + 1;
            }

            public static void Sair()
            {
                profundidade = profundidade - 1;
                if (profundidade > 0)
                    return;
                profundidade = 0;
                if (item != null && item.m_shared != null)
                    item.m_shared.m_attackStatusEffect = anterior;
                if (mexeuFacada && armaFacada != null && armaFacada.m_shared != null)
                    armaFacada.m_shared.m_backstabBonus = facadaAntes;
                item = null;
                anterior = null;
                armaFacada = null;
                mexeuFacada = false;
            }

            static void Preparar(Humanoid quem)
            {
                item = null;
                anterior = null;
                armaFacada = null;
                mexeuFacada = false;
                if (Inst == null || !Inst.Ligado.Value || quem != Player.m_localPlayer)
                    return;
                ItemDrop.ItemData arma = quem.GetCurrentWeapon();
                if (arma == null || arma.m_shared == null)
                    return;
                float extraFacada = Parte(LerGravado(arma).fatia, 13);
                if (extraFacada > 0.001f)
                {
                    facadaAntes = arma.m_shared.m_backstabBonus;
                    arma.m_shared.m_backstabBonus = facadaAntes + extraFacada;
                    armaFacada = arma;
                    mexeuFacada = true;
                }
                if (arma.m_shared.m_attackStatusEffect != null)
                    return;
                Bonus bonus = LerGravado(arma);
                StatusEffect efeito = AcharEfeito(bonus.ataque);
                if (efeito == null)
                    return;
                item = arma;
                anterior = arma.m_shared.m_attackStatusEffect;
                arma.m_shared.m_attackStatusEffect = efeito;
            }
        }

        [HarmonyPatch(typeof(GameCamera), "UpdateMouseCapture")]
        static class SoltaCursor
        {
            static void Postfix()
            {
                if (!Aberto)
                    return;
                ZCursor.LockState = CursorLockMode.None;
                ZCursor.Show();
            }
        }

        [HarmonyPatch(typeof(Player), "TakeInput")]
        static class SemJogo
        {
            static void Postfix(ref bool __result)
            {
                if (Aberto)
                    __result = false;
            }
        }

        [HarmonyPatch(typeof(PlayerController), "TakeInput")]
        static class SemComando
        {
            static void Postfix(ref bool __result)
            {
                if (Aberto)
                    __result = false;
            }
        }

        [HarmonyPatch(typeof(Menu), "Update")]
        static class SemPausa
        {
            static bool Prefix()
            {
                if (quadroSemPausa == Time.frameCount)
                    return false;
                if (!Aberto || !ZInput.GetKeyDown(KeyCode.Escape, true))
                    return true;
                Aberto = false;
                quadroSemPausa = Time.frameCount;
                return false;
            }
        }

        [HarmonyPatch(typeof(ZInput), "GetMouseDelta")]
        static class SemOlhar
        {
            static bool Prefix(ref Vector2 __result)
            {
                if (!Aberto)
                    return true;
                __result = Vector2.zero;
                return false;
            }
        }

        [HarmonyPatch(typeof(ZInput), "GetMouseButton")]
        static class SemClique
        {
            static bool Prefix(ref bool __result)
            {
                if (!Aberto)
                    return true;
                __result = false;
                return false;
            }
        }

        [HarmonyPatch(typeof(ZInput), "GetMouseButtonUp")]
        static class SemSolta
        {
            static bool Prefix(ref bool __result)
            {
                if (!Aberto)
                    return true;
                __result = false;
                return false;
            }
        }

        static void GuardarPeca(ItemDrop.ItemData item)
        {
            if (DadosMelhoria != null || item == null || item.m_customData == null)
                return;
            string texto;
            if (!item.m_customData.TryGetValue(Chave, out texto) || texto == null || texto == "")
                return;
            DadosMelhoria = new Dictionary<string, string>(item.m_customData);
            if (item.m_shared != null)
                NomeMelhoria = item.m_shared.m_name;
            if (item.m_dropPrefab != null)
                PrefabMelhoria = item.m_dropPrefab.name;
        }

        static void ColarPeca(ItemDrop.ItemData item)
        {
            if (DadosMelhoria == null || item == null)
                return;
            bool mesmo = false;
            if (NomeMelhoria != null && item.m_shared != null && item.m_shared.m_name == NomeMelhoria)
                mesmo = true;
            if (!mesmo && PrefabMelhoria != null && item.m_dropPrefab != null && item.m_dropPrefab.name == PrefabMelhoria)
                mesmo = true;
            if (!mesmo)
                return;
            if (item.m_customData == null)
                item.m_customData = new Dictionary<string, string>();
            foreach (KeyValuePair<string, string> par in DadosMelhoria)
            {
                string ja;
                if (!item.m_customData.TryGetValue(par.Key, out ja) || ja == null || ja == "")
                    item.m_customData[par.Key] = par.Value;
            }
        }

        static void LimparPeca()
        {
            DadosMelhoria = null;
            NomeMelhoria = null;
            PrefabMelhoria = null;
        }

        [HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
        static class GuardaMelhoria
        {
            static void Prefix(InventoryGui __instance)
            {
                DentroMelhoria++;
                LimparPeca();
                if (CampoMelhoria == null)
                    return;
                GuardarPeca(CampoMelhoria.GetValue(__instance) as ItemDrop.ItemData);
            }

            static void Postfix()
            {
                DentroMelhoria--;
                if (DentroMelhoria < 0)
                    DentroMelhoria = 0;
                LimparPeca();
            }
        }

        [HarmonyPatch(typeof(Inventory), "RemoveItem", new System.Type[] { typeof(ItemDrop.ItemData) })]
        static class GuardaAoTirar
        {
            static void Prefix(ItemDrop.ItemData item)
            {
                if (DentroMelhoria <= 0)
                    return;
                GuardarPeca(item);
            }
        }

        [HarmonyPatch(typeof(Inventory), "AddItem", new System.Type[] { typeof(string), typeof(int), typeof(int), typeof(int), typeof(long), typeof(string), typeof(Vector2i), typeof(bool), typeof(bool), typeof(bool) })]
        static class CopiaNaMelhoria
        {
            static void Postfix(ItemDrop.ItemData __result)
            {
                if (DentroMelhoria <= 0)
                    return;
                ColarPeca(__result);
            }
        }

        [HarmonyPatch(typeof(Inventory), "AddItem", new System.Type[] { typeof(string), typeof(int), typeof(int), typeof(int), typeof(long), typeof(string), typeof(bool), typeof(bool) })]
        static class CopiaNaMelhoriaCurta
        {
            static void Postfix(ItemDrop.ItemData __result)
            {
                if (DentroMelhoria <= 0)
                    return;
                ColarPeca(__result);
            }
        }
    }
}
