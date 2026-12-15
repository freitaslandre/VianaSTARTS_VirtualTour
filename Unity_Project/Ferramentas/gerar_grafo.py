# Gera Viana_Triplanar.shadergraph (URP Lit) com um nó Custom Function (ficheiro Viana_Triplanar.hlsl).
# Uso: python -I gerar_grafo.py <saida.shadergraph> <guid_do_hlsl>
import sys, json, uuid

out_path, hlsl_guid = sys.argv[1], sys.argv[2]
objs = []
def nid(): return uuid.uuid4().hex
def add(o): objs.append(o); return o
def ref(o): return {"m_Id": o["m_ObjectId"]}
def pos(x, y, w=200.0, h=120.0):
    return {"m_Expanded": True, "m_Position": {"serializedVersion": "2", "x": x, "y": y, "width": w, "height": h}}

V0 = {"x": 0.0, "y": 0.0, "z": 0.0}; V4 = {"x": 0.0, "y": 0.0, "z": 0.0, "w": 0.0}
def slot(tipo, sid, nome, saida, valor=None, extra=None, stage=3, shader_name=None):
    o = {"m_SGVersion": 0, "m_Type": "UnityEditor.ShaderGraph." + tipo, "m_ObjectId": nid(), "m_Id": sid,
         "m_DisplayName": nome, "m_SlotType": 1 if saida else 0, "m_Hidden": False,
         "m_ShaderOutputName": shader_name or nome, "m_StageCapability": stage}
    if tipo in ("Vector1MaterialSlot",):
        o.update({"m_Value": valor or 0.0, "m_DefaultValue": valor or 0.0, "m_Labels": []})
    elif tipo in ("Vector3MaterialSlot",):
        o.update({"m_Value": V0, "m_DefaultValue": V0, "m_Labels": []})
    elif tipo in ("Vector4MaterialSlot",):
        o.update({"m_Value": V4, "m_DefaultValue": V4, "m_Labels": []})
    elif tipo == "BooleanMaterialSlot":
        o.update({"m_Value": False, "m_DefaultValue": False})
    elif tipo == "Texture2DInputMaterialSlot":
        o.update({"m_BareResource": False, "m_Texture": {"m_SerializedTexture": "", "m_Guid": ""}, "m_DefaultType": 0})
    elif tipo == "Texture2DMaterialSlot":
        o.update({"m_BareResource": False})
    if extra: o.update(extra)
    return add(o)

def node(tipo, nome, slots, x, y, extra=None, sgv=0):
    o = {"m_SGVersion": sgv, "m_Type": "UnityEditor.ShaderGraph." + tipo, "m_ObjectId": nid(), "m_Group": {"m_Id": ""},
         "m_Name": nome, "m_DrawState": pos(x, y), "m_Slots": [ref(s) for s in slots], "synonyms": [],
         "m_Precision": 0, "m_PreviewExpanded": False, "m_DismissedVersion": 0, "m_PreviewMode": 0,
         "m_CustomColors": {"m_SerializableColors": []}}
    if extra: o.update(extra)
    return add(o)

edges = []
def ligar(n_out, s_out, n_in, s_in):
    edges.append({"m_OutputSlot": {"m_Node": ref(n_out), "m_SlotId": s_out["m_Id"]},
                  "m_InputSlot": {"m_Node": ref(n_in), "m_SlotId": s_in["m_Id"]}})

# ---------------- Propriedades ----------------
def prop_base(tipo, nome, ref_name, sgv=0):
    return {"m_SGVersion": sgv, "m_Type": "UnityEditor.ShaderGraph.Internal." + tipo, "m_ObjectId": nid(),
            "m_Guid": {"m_GuidSerialized": str(uuid.uuid4())}, "m_Name": nome, "m_DefaultRefNameVersion": 1,
            "m_RefNameGeneratedByDisplayName": nome, "m_DefaultReferenceName": ref_name, "m_OverrideReferenceName": "",
            "m_GeneratePropertyBlock": True, "m_UseCustomSlotLabel": False, "m_CustomSlotLabel": "",
            "m_DismissedVersion": 0, "m_Precision": 0, "overrideHLSLDeclaration": False, "hlslDeclarationOverride": 0,
            "m_Hidden": False}
def p_tex(nome, ref_name, default_type, main=False):
    o = prop_base("Texture2DShaderProperty", nome, ref_name)
    o.update({"m_Value": {"m_SerializedTexture": "", "m_Guid": ""}, "isMainTexture": main, "useTilingAndOffset": False,
              "m_Modifiable": True, "m_DefaultType": default_type})
    return add(o)
def p_float(nome, ref_name, v, slider=None):
    o = prop_base("Vector1ShaderProperty", nome, ref_name, 1)
    o.update({"m_Value": v, "m_FloatType": 1 if slider else 0, "m_RangeValues": {"x": slider[0], "y": slider[1]} if slider else {"x": 0.0, "y": 1.0}})
    return add(o)
def p_color(nome, ref_name):
    o = prop_base("ColorShaderProperty", nome, ref_name, 3)
    o.update({"m_Value": {"r": 1.0, "g": 1.0, "b": 1.0, "a": 1.0}, "isMainColor": True, "m_ColorMode": 0})
    return add(o)
def p_bool(nome, ref_name):
    o = prop_base("BooleanShaderProperty", nome, ref_name); o.update({"m_Value": False}); return add(o)

P_base = p_tex("Textura", "_BaseMap", 0, True)          # 0 = branca
P_bump = p_tex("Normal", "_BumpMap", 3)                 # 3 = normal plana
P_cor = p_color("Cor", "_BaseColor")
P_esc = p_float("Escala (m)", "_Escala", 2.0)
P_nit = p_float("Nitidez da mistura", "_Nitidez", 8.0, (1.0, 32.0))
P_fn = p_float("Forca da normal", "_ForcaNormal", 1.0, (0.0, 2.0))
P_su = p_float("Suavidade (multiplicador)", "_Suavidade", 1.0, (0.0, 4.0))
P_me = p_float("Metalico", "_Metalico", 0.0, (0.0, 1.0))
P_obj = p_bool("Espaco do objeto", "_EspacoObjeto")
props = [P_base, P_bump, P_cor, P_esc, P_nit, P_fn, P_su, P_me, P_obj]

def prop_node(p, x, y):
    t = p["m_Type"].split(".")[-1]
    tipo = {"Texture2DShaderProperty": "Texture2DMaterialSlot", "ColorShaderProperty": "Vector4MaterialSlot",
            "Vector1ShaderProperty": "Vector1MaterialSlot", "BooleanShaderProperty": "BooleanMaterialSlot"}[t]
    s = slot(tipo, 0, p["m_Name"], True, shader_name="Out")
    n = node("PropertyNode", "Property", [s], x, y, {"m_Property": ref(p)})
    return n, s

# ---------------- Nós de entrada ----------------
def pos_node(space, y):
    s = slot("Vector3MaterialSlot", 0, "Out", True)
    return node("PositionNode", "Position", [s], -1200.0, y, {"m_Space": space, "m_PositionSource": 0}, 1), s
def nrm_node(space, y):
    s = slot("Vector3MaterialSlot", 0, "Out", True)
    return node("NormalVectorNode", "Normal Vector", [s], -1200.0, y, {"m_Space": space}), s

# ---------------- Custom Function ----------------
entradas = [("PosWS", "Vector3MaterialSlot"), ("NormalWS", "Vector3MaterialSlot"), ("PosOS", "Vector3MaterialSlot"),
            ("NormalOS", "Vector3MaterialSlot"), ("BaseMap", "Texture2DInputMaterialSlot"), ("BumpMap", "Texture2DInputMaterialSlot"),
            ("BaseColor", "Vector4MaterialSlot"), ("Escala", "Vector1MaterialSlot"), ("Nitidez", "Vector1MaterialSlot"),
            ("ForcaNormal", "Vector1MaterialSlot"), ("Suavidade", "Vector1MaterialSlot"), ("EspacoObjeto", "BooleanMaterialSlot")]
saidas = [("Cor", "Vector3MaterialSlot"), ("Smooth", "Vector1MaterialSlot"), ("NormalOut", "Vector3MaterialSlot")]
cf_in = {}; cf_out = {}; sid = 0
for nome, t in entradas: cf_in[nome] = slot(t, sid, nome, False); sid += 1
for nome, t in saidas: cf_out[nome] = slot(t, sid, nome, True); sid += 1
CF = node("CustomFunctionNode", "ViaTriplanar (Custom Function)", list(cf_in.values()) + list(cf_out.values()),
          -500.0, 0.0, {"synonyms": ["code", "HLSL"], "m_SourceType": 0, "m_FunctionName": "ViaTriplanar",
                         "m_FunctionSource": hlsl_guid, "m_FunctionSourceUsePragmas": True, "m_FunctionBody": ""}, 1)

n, s = pos_node(4, -400.0); ligar(n, s, CF, cf_in["PosWS"])     # 4 = mundo absoluto
n, s = nrm_node(2, -280.0); ligar(n, s, CF, cf_in["NormalWS"])  # 2 = mundo
n, s = pos_node(0, -160.0); ligar(n, s, CF, cf_in["PosOS"])     # 0 = objeto
n, s = nrm_node(0, -40.0); ligar(n, s, CF, cf_in["NormalOS"])
y = 80.0
for p, alvo in [(P_base, "BaseMap"), (P_bump, "BumpMap"), (P_cor, "BaseColor"), (P_esc, "Escala"), (P_nit, "Nitidez"),
                (P_fn, "ForcaNormal"), (P_su, "Suavidade"), (P_obj, "EspacoObjeto")]:
    n, s = prop_node(p, -900.0, y); ligar(n, s, CF, cf_in[alvo]); y += 50.0
N_me, S_me = prop_node(P_me, -300.0, 300.0)

# ---------------- Blocos (vértice e fragmento) ----------------
def bloco(desc, tipo, nome, stage, extra=None, valor=None):
    s = slot(tipo, 0, nome, False, valor=valor, stage=stage, extra=extra)
    n = node("BlockNode", desc, [s], 0.0, 0.0, {"m_SerializedDescriptor": desc, "m_PreviewExpanded": True})
    return n, s
vb = [bloco("VertexDescription.Position", "PositionMaterialSlot", "Position", 1, {"m_Value": V0, "m_DefaultValue": V0, "m_Labels": [], "m_Space": 0}),
      bloco("VertexDescription.Normal", "NormalMaterialSlot", "Normal", 1, {"m_Value": V0, "m_DefaultValue": V0, "m_Labels": [], "m_Space": 0}),
      bloco("VertexDescription.Tangent", "TangentMaterialSlot", "Tangent", 1, {"m_Value": V0, "m_DefaultValue": V0, "m_Labels": [], "m_Space": 0})]
cor_extra = {"m_Value": {"x": 0.5, "y": 0.5, "z": 0.5}, "m_DefaultValue": {"x": 0.5, "y": 0.5, "z": 0.5}, "m_Labels": [],
             "m_ColorMode": 0, "m_DefaultColor": {"r": 0.5, "g": 0.5, "b": 0.5, "a": 1.0}}
B_cor = bloco("SurfaceDescription.BaseColor", "ColorRGBMaterialSlot", "Base Color", 2, cor_extra)
B_nrm = bloco("SurfaceDescription.NormalWS", "NormalMaterialSlot", "Normal (World Space)", 2, {"m_Value": V0, "m_DefaultValue": V0, "m_Labels": [], "m_Space": 2})
B_met = bloco("SurfaceDescription.Metallic", "Vector1MaterialSlot", "Metallic", 2)
B_suv = bloco("SurfaceDescription.Smoothness", "Vector1MaterialSlot", "Smoothness", 2, valor=0.5)
B_emi = bloco("SurfaceDescription.Emission", "ColorRGBMaterialSlot", "Emission", 2,
              {"m_Value": V0, "m_DefaultValue": V0, "m_Labels": [], "m_ColorMode": 1, "m_DefaultColor": {"r": 0.0, "g": 0.0, "b": 0.0, "a": 1.0}})
B_oc = bloco("SurfaceDescription.Occlusion", "Vector1MaterialSlot", "Ambient Occlusion", 2, valor=1.0)
# nomes de saída dos blocos têm de ser os nomes internos
B_cor[1]["m_ShaderOutputName"] = "BaseColor"; B_nrm[1]["m_ShaderOutputName"] = "NormalWS"
B_oc[1]["m_ShaderOutputName"] = "Occlusion"
fb = [B_cor, B_nrm, B_met, B_suv, B_emi, B_oc]
ligar(CF, cf_out["Cor"], B_cor[0], B_cor[1])
ligar(CF, cf_out["NormalOut"], B_nrm[0], B_nrm[1])
ligar(CF, cf_out["Smooth"], B_suv[0], B_suv[1])
ligar(N_me, S_me, B_met[0], B_met[1])

# ---------------- Alvo URP Lit ----------------
lit = add({"m_SGVersion": 2, "m_Type": "UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget", "m_ObjectId": nid(),
           "m_WorkflowMode": 1, "m_NormalDropOffSpace": 2, "m_ClearCoat": False, "m_BlendModePreserveSpecular": True})
tgt = add({"m_SGVersion": 1, "m_Type": "UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget", "m_ObjectId": nid(),
           "m_Datas": [], "m_ActiveSubTarget": ref(lit), "m_AllowMaterialOverride": False, "m_SurfaceType": 0, "m_ZTestMode": 4,
           "m_ZWriteControl": 0, "m_AlphaMode": 0, "m_RenderFace": 2, "m_AlphaClip": False, "m_CastShadows": True,
           "m_ReceiveShadows": True, "m_DisableTint": False, "m_AdditionalMotionVectorMode": 0, "m_AlembicMotionVectors": False,
           "m_SupportsLODCrossFade": False, "m_CustomEditorGUI": "", "m_SupportVFX": False})
cat = add({"m_SGVersion": 0, "m_Type": "UnityEditor.ShaderGraph.CategoryData", "m_ObjectId": nid(), "m_Name": "",
           "m_ChildObjectList": [ref(p) for p in props]})

nodes = [o for o in objs if o["m_Type"].endswith("Node")]
graph = {"m_SGVersion": 3, "m_Type": "UnityEditor.ShaderGraph.GraphData", "m_ObjectId": nid(),
         "m_Properties": [ref(p) for p in props], "m_Keywords": [], "m_Dropdowns": [], "m_CategoryData": [ref(cat)],
         "m_Nodes": [ref(n) for n in nodes], "m_GroupDatas": [], "m_StickyNoteDatas": [], "m_Edges": edges,
         "m_VertexContext": {"m_Position": {"x": 0.0, "y": -300.0}, "m_Blocks": [ref(b[0]) for b in vb]},
         "m_FragmentContext": {"m_Position": {"x": 0.0, "y": 0.0}, "m_Blocks": [ref(b[0]) for b in fb]},
         "m_PreviewData": {"serializedMesh": {"m_SerializedMesh": "{\"mesh\":{\"instanceID\":0}}", "m_Guid": ""}, "preventRotation": False},
         "m_Path": "Viana", "m_GraphPrecision": 1, "m_PreviewMode": 2, "m_OutputNode": {"m_Id": ""}, "m_SubDatas": [],
         "m_ActiveTargets": [ref(tgt)]}

with open(out_path, "w", encoding="utf-8", newline="\n") as f:
    f.write(json.dumps(graph, indent=4) + "\n\n")
    for o in objs:
        f.write(json.dumps(o, indent=4) + "\n\n")
print("ok", len(objs) + 1, "objetos,", len(edges), "ligações")
