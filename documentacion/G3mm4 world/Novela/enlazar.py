import re,os,glob,sys
DRY="--dry" in sys.argv
CAPS="--caps" in sys.argv
NOV="--novela" in sys.argv
ALL=CAPS or NOV
E=[ # (regex, nota[, capítulos]) — con un tercer elemento, solo en --caps y solo en los capítulos
     # cuyo prefijo de dos cifras cumple la condición (palabras que cambian de dueño según el capítulo)
 (r"sintéticos grises(?: del Cónclave)?","Sociedad y Facciones/Guardias_Sinteticos_del_Conclave"),
 (r"mano (?:abierta )?con (?:el|un) ojo(?: en la palma)?","Frases y Motivos/La_Mano_con_el_Ojo"),
 (r"nave de los visores rojos","Zonas/Lugares/Taller_bajo_el_Vertedero"),(r"Sector 4","Zonas/Sectores/Sector_4"),
 (r"[Hh]ospital del Cónclave","Zonas/Lugares/Hospital_del_Conclave"),
 (r"Codificador(?= joven| enviado)|el Codificador|El Codificador","Novela/Continuidad/Personajes_Menores#El Codificador enviado",lambda c:c=="18"),
 (r"pluma de cristal(?= cruzada| bordada)|sello de la pluma de cristal","Objetos/Sello_del_Archivo_Supremo"),
 (r"[Mm]onitor ámbar","Objetos/Monitor_Ambar"),(r"[Qq]ue conste(?: que no consta)?","Frases y Motivos/Que_Conste"),
 (r"[Tt]e quiero en bucle","Frases y Motivos/Te_Quiero_en_Bucle"),(r"forja blanca","Zonas/Lugares/Forja_Blanca"),
 (r"alabarda(?: de plasma)?","Objetos/Alabarda_de_Aegis-7",lambda c:c not in("00","01","06","19","20")),
 (r"mapa de hilos rojos|hilos rojos","Objetos/Mapa_de_Hilos_Rojos"),
 (r"cuaderno (?:pequeño de tapas negras|de tapas negras|negro)","Objetos/Cuaderno_de_Kade"),
 (r"huellas de (?:la |una )?carreta","Objetos/Huellas_de_Carreta"),
 (r"carreta","Objetos/Carreta_de_Ash",lambda c:c not in("00","04")),
 (r"collar(?: de metal oscuro)?","Objetos/Collar_de_Cinder",lambda c:c>="14"),
 (r"(?:el |El )enlace(?: del cristal)?","Objetos/Enlace_de_Voz"),
 (r"[Dd]os copas(?! [A-Z])","Objetos/Dos_Copas_de_Vino"),
 (r"brazo de latón","Objetos/Brazo_Mecanico_de_Marius",lambda c:c not in("13","14","15")),
 (r"brazo de latón","Objetos/Brazo_de_Laton_de_Holloway",lambda c:c in("13","14","15")),
 (r"saco marrón","Objetos/Saco_Marron"),(r"pétalos de luz","Objetos/Petalos_de_Luz"),
 (r"placa del hombro","Objetos/Placa_del_Hombro"),(r"almacén de Kade","Zonas/Lugares/Almacen_de_Kade"),
 (r"pistola de clavos","Objetos/Pistola_de_Clavos"),(r"nota de tiza","Objetos/Nota_de_Tiza_4471"),
 (r"libro de cuentas","Objetos/Libro_de_Cuentas_de_ASH-0",lambda c:c!="00"),
 (r"recibo de la báscula","Objetos/Recibo_de_la_Bascula"),(r"número de serie","Objetos/Numero_de_Serie_de_la_Nuca"),
 (r"tarjeta de protocolo","Objetos/Tarjeta_de_Protocolo"),
 (r"Marius","Characters/Detective_Veterano"),(r"Hollín","Tecnologia y Hardware/Familiar_Mecanico"),
 (r"G3MM4","Characters/G3MM4"),(r"Aegis-7","Characters/Aegis-7"),(r"Vesper","Characters/Vesper"),
 (r"Silas","Characters/Silas"),(r"Tessa","Characters/Tessa"),(r"Kade","Characters/Kade"),
 (r"Solace(?: Verrin)?","Characters/Solace_Verrin"),(r"Cinder(?: Vale)?","Characters/Cinder_Vale"),
 (r"Halcyon(?: Dree)?","Characters/Halcyon_Dree"),(r"Ori-6","Characters/Ori-6"),(r"Ori-8","Characters/Ori-8"),
 (r"Eidolon(?:-404)?","Characters/Eidolon-404"),(r"Nim(?: Tallow)?","Characters/Nim_Tallow"),
 (r"Ash(?: Corvin Vale)?|Corvin(?: Vale)?","Characters/Ash_Corvin_Vale"),
 (r"La Válvula|la Válvula","Zonas/Lugares/La_Valvula"),(r"Telar de Seda","Zonas/Lugares/Telar_de_Seda"),
 (r"Fundición de las Siete Calderas","Zonas/Lugares/Fundicion_Siete_Calderas"),(r"(?:El |el )?Pulpo","Zonas/Lugares/El_Pulpo"),
 (r"Bastión de Cristal","Zonas/Lugares/Hotel_Neon_Lotus"),(r"Habitación 404","Zonas/Ubicaciones Clave/Habitacion_404"),
 (r"Vertedero de Hierro","Zonas/Ubicaciones Clave/Vertedero_de_Hierro"),(r"Sector 7","Zonas/Sectores/Sector_7"),
 (r"Mainframe(?: Arcane)?","Zonas/Ubicaciones Clave/Mainframe_Arcane"),(r"Niebla de Memoria","Sistemas de Gameplay/Niebla_de_Memoria"),
 (r"Lengua Ancestral","Energia y Metafisica/Lengua_Ancestral"),(r"Bajo Dialecto","Sociedad y Facciones/Bajo_Dialecto"),
 (r"Flux(?:-Arcano)?","Energia y Metafisica/Flux-Arcano"),(r"El Verbo|el Verbo","Energia y Metafisica/El_Verbo"),
 (r"(?:la |La )?Orden (?:de|del) Cénit-Script","Sociedad y Facciones/La_Orden_de_Cénit-Script"),
 (r"Fragmentadores","Sociedad y Facciones/Los_Fragmentadores"),(r"Cristal(?:es)? de Memoria","Tecnologia y Hardware/Cristal_de_Memoria"),
 (r"Puertos de Latón","Tecnologia y Hardware/Puertos_de_Laton"),(r"Shock de Retroalimentación","Sistemas de Gameplay/Shock_de_Retroalimentacion"),
 (r"Rune[- ]Hacking(?: Sintáctico)?","Sistemas de Gameplay/Rune_Hacking_Sintactico"),
 (r"Flor de Cristal|Cónclave|Gremio de los Forjadores de Vapor","Corpos/Corporaciones_Ciudad"),
 (r"Rhea Coss|Rhea","Characters/Rhea_Coss"),(r"Holloway","Characters/Brask_Holloway"),
 (r"Tribunal del Verbo","Zonas/Lugares/Tribunal_del_Verbo"),(r"Archivo Supremo","Zonas/Lugares/Archivo_Supremo"),
 (r"Archivo Profundo","Zonas/Lugares/Archivo_Profundo"),(r"Distrito de Vapor","Zonas/Lugares/Distrito_de_Vapor"),
 (r"[Cc]alle Mecha de Hierro","Zonas/Lugares/Calle_Mecha_de_Hierro"),(r"Protocolo Delta","Tecnologia y Hardware/Protocolo_Delta"),
 (r"[Cc]alle de los Caldereros","Zonas/Lugares/Taller_de_Tessa"),
 (r"Archivista Supremo","Characters/Archivista_Supremo"),(r"Aguja de Silencio|aguja de Silencio","Objetos/Aguja_de_Silencio"),
 (r"Protocolo de [Cc]ompensación","Tecnologia y Hardware/Protocolo_de_Compensacion"),(r"Protocolo Silencio","Tecnologia y Hardware/Protocolo_Silencio"),
 (r"[Cc]ámara fría","Zonas/Lugares/Camara_Fria"),(r"[Cc]ompuerta de escoria","Zonas/Lugares/Compuerta_de_Escoria"),
 (r"[Ll]ibro de registro","Objetos/Libro_de_Registro"),(r"[Mm]anifiesto","Objetos/Manifiesto_de_ASH-0"),
 (r"herrero(?! con mala suerte)","Characters/El_Herrero"),(r"[Tt]ranvía magnético","Objetos/Tranvia_Magnetico"),
 (r"[Gg]ólems? silenciados?","Sociedad y Facciones/Golems_Silenciados"),(r"[Nn]ovena noche|noche novena","Energia y Metafisica/La_Novena_Noche"),
 (r"[Bb]isagras?","Energia y Metafisica/Bisagras"),(r"[Mm]uletilla","Frases y Motivos/La_Muletilla"),
 (r"[Hh]uso","Objetos/Huso_de_Hilar"),(r"[Mm]ono gris","Objetos/Mono_Gris_de_Servicio"),
 (r"[Rr]una rastreadora","Objetos/Runa_Rastreadora"),(r"[Bb]áscula(?! de cristales)","Zonas/Lugares/Bascula_de_la_Fundicion"),
 (r"[Aa]scensores de luz","Objetos/Ascensores_de_Luz"),(r"[Pp]royector háptico|[Pp]royector(?= de debajo de la cama)","Objetos/Proyector_Haptico"),
 (r"(?:el |El )?Habla","Sociedad y Facciones/Bajo_Dialecto"),(r"(?:la |La )Orden","Sociedad y Facciones/La_Orden_de_Cénit-Script"),
 (r"Cénit|Substrato|Lexicora","Zonas/Sectores_Ciudad"),(r"Tribunal","Zonas/Lugares/Tribunal_del_Verbo"),
 (r"Ciudad Alta","Zonas/Sectores_Ciudad"),(r"Distrito de Transmutación","Zonas/Sectores_Ciudad"),
 (r"Codificador(?:a|es|as)?|Codificación","Sociedad y Facciones/Codificadores"),
 (r"Inquisidor Mudo","Characters/Ash_Corvin_Vale"),(r"ASH-0","Characters/Ash_Corvin_Vale"),
 (r"[Ii]nquisidor(?:a|es|as)?(?: de campo)?|Aegis","Sociedad y Facciones/Inquisidores"),
 (r"Dogma","Frases y Motivos/El_Dogma"),(r"Unificación","Energia y Metafisica/La_Unificacion"),(r"Tico","Novela/Continuidad/Personajes_Menores#Tico"),
 (r"Capilla de la Primera Compilación","Zonas/Lugares/Capilla_de_la_Primera_Compilacion"),
 (r"colmena de la calle Tornillo|calle Tornillo","Zonas/Lugares/Colmena_de_la_Calle_Tornillo"),
 (r"sello de paso","Objetos/Sello_de_Paso"),
 (r"catálogo(?: del Cónclave)?","Objetos/Catalogo_de_la_Subasta",lambda c:c>="18"),
 (r"nave de debajo del Vertedero","Zonas/Lugares/Taller_bajo_el_Vertedero"),
 (r"Administradora","Characters/La_Administradora"),(r"libros (?:de verdad )?del Telar","Objetos/Libros_del_Telar"),
 (r"elevador(?= de la columna)|elevador de la columna","Zonas/Lugares/Elevador_de_la_Columna"),
 (r"sala de la cúpula verde","Zonas/Lugares/Hospital_del_Conclave"),
 (r"SILENCE_ALL","Tecnologia y Hardware/SILENCE_ALL"),(r"(?:los |Los )?Constructores","Sociedad y Facciones/Los_Constructores"),
 (r"gólem de media cara de latón","Novela/Continuidad/Personajes_Menores#El gólem de media cara de latón"),(r"carteles del equipo extraviado","Objetos/Cartel_del_Equipo_Extraviado"),(r"[Ee]dicto","Objetos/Edicto_de_Halcyon",lambda c:c>="26"),(r"Archivista emérito","Characters/Archivista_Supremo"),(r"(?<=[Ll]a )Archivista(?! Supremo)","Characters/Halcyon_Dree",lambda c:c>="15"),
 (r"Gran Reseteo","Tecnologia y Hardware/El_Gran_Reseteo"),(r"[Pp]rimera página","Energia y Metafisica/La_Primera_Pagina"),
 (r"(?:la|La) raíz(?! de la raíz)","Zonas/Ubicaciones Clave/La_Raiz"),(r"(?:el |del |al )gabinete(?! privado)","Sociedad y Facciones/El_Gabinete"),
 (r"[Ee]xpediente de forja","Objetos/Expediente_de_Forja"),(r"maestro forjador(?: del Archivo)?","Novela/Continuidad/Personajes_Menores#El maestro forjador del Archivo"),
 (r"[Ee]quipo extraviado del Archivo Supremo","Objetos/Cartel_del_Equipo_Extraviado"),
 (r"compuerta (?:vieja )?de los pozos de drenaje","Zonas/Lugares/Compuerta_de_Drenaje"),(r"sello de cobre|sello de su rango","Objetos/Sello_de_Rango_de_Marius"),
 (r"[Nn]ivel raíz","Zonas/Ubicaciones Clave/Mainframe_Arcane"),(r"CASO 05","Casos/Caso5"),
 (r"[Gg]uardia del Archivo|ranuras? blancas?","Sociedad y Facciones/Guardia_del_Archivo"),(r"[Ll]laves de administración(?: del Mainframe)?","Tecnologia y Hardware/Llaves_de_Administracion"),(r"CASO 04","Casos/Caso4"),
 (r"caja de latón del tamaño de un armario","Zonas/Lugares/Caja_de_la_Rampa"),
 (r"vendedora de setas","Novela/Continuidad/Personajes_Menores#La vendedora de setas"),
 (r"Gemma","Characters/G3MM4"),(r"Vertedero","Zonas/Ubicaciones Clave/Vertedero_de_Hierro"),(r"Telar","Zonas/Lugares/Telar_de_Seda"),
 (r"Archivista","Characters/Archivista_Supremo"),(r"Bastión|Neon Lotus","Zonas/Lugares/Hotel_Neon_Lotus"),
 (r"Niebla","Sistemas de Gameplay/Niebla_de_Memoria"),(r"Gremio","Corpos/Corporaciones_Ciudad"),
 (r"Fundición","Zonas/Lugares/Fundicion_Siete_Calderas"),(r"Transmutación","Zonas/Sectores_Ciudad"),
 (r"BioTech|Vida Sintética","Corpos/Corporaciones_Ciudad"),
 (r"CASO 01","Casos/Caso1"),(r"CASO 02","Casos/Caso2"),(r"CASO 03","Casos/Caso3"),
 (r"Ori","ORI"),
 (r"(?<!era un )[Ss]ótano(?: de Marius)?(?! debajo de una casa de empeños)","Zonas/Lugares/Laboratorio_de_Marius"),
 ("|".join(["ABIERTO","SALIDA","PELIGRO","BUSCADO","HABITACIÓN","RESERVADA","DOS COPAS","VINO","ILEGAL","CIRUGÍA","SERVICIO","LIMPIAR",
 "PRECIO","CERRADO","CONSENTIMIENTO","POR LA PRESENTE","RENUNCIA","BISTURÍ","CÁMARA FRÍA","EFECTO SECUNDARIO","CONSTANTES",
 "SE LE ADVIERTE","PROTOCOLO DELTA","APAGÓN","LIBRO DE REGISTRO","DISCREPANCIA","COMPUERTA DE ESCORIA","NÚMERO DE SERIE",
 "CHATARRA","FUNDIR","DEBE DE HABER","MANIFIESTO QUEBRADO","DEUDA","LLAVE","SUMINISTRO"]),"Tecnologia y Hardware/Shards_de_G3MM4"),
 (r"4471","Objetos/Unidad_4471"),(r"4502","Objetos/Chasis_4502"),(r"[Gg]litch","Energia y Metafisica/El_Glitch"),
]
E=[e for e in E if e[1]=="ORI" or os.path.exists(e[1].split("#")[0]+".md")]

SKIPF={"Casos/Plantilla_Casos"}
B=r"(?<![\wÀ-ÿ\-/])(%s)(?![\wÀ-ÿ\-])"
tot=0
for p in sorted(glob.glob("**/*.md",recursive=True)):
    n=p[:-3]
    if n in SKIPF: continue
    if CAPS and not n.startswith("Novela/Capitulos/"): continue
    if NOV and (not n.startswith("Novela/") or n.startswith("Novela/Capitulos/")): continue
    if not ALL and n.startswith("Novela/"): continue
    t=open(p).read()
    m=re.match(r"---\n.*?\n---\n",t,re.S); fm=m.group(0) if m else ""; body=t[len(fm):]
    H="\n## 📖 Aparece en la novela"; tail=""
    if H in body: body,tail=body.split(H,1); tail=H+tail
    linked=set(x.split("|")[0].split("#")[0].strip() for x in re.findall(r"\[\[([^\]]+)\]\]",fm+body))
    linked|={x.split("/")[-1] for x in linked}
    out=[];infence=False;added=[]
    lines=body.split("\n")
    for i,l in enumerate(lines):
        if l.startswith("```"): infence=not infence
        if infence: continue
        if not ALL and (l.startswith("#") or l.lstrip().startswith("|") or l.startswith(">")): continue
        if l.startswith("# "): continue
        if l.startswith("#") and n.endswith("Personajes_Menores"): continue  # las anclas #Sección dependen del texto plano
        sep="\\|" if l.lstrip().startswith("|") else "|"
        for e in E:
            rx,nota=e[0],e[1]
            if len(e)>2 and not (CAPS and e[2](os.path.basename(n)[:2])): continue
            if nota=="ORI":
                if not CAPS: continue
                nota="Characters/Ori-6" if os.path.basename(n)[:2] in ("00","12","19") else "Characters/Ori-8"
            if nota.split("#")[0]==n or (not ALL and (nota in linked or nota.split("/")[-1] in linked)): continue
            # split line into linkable segments (outside [[..]] and `..`)
            parts=re.split(r"(\[\[.*?\]\]|`[^`]*`)",l)
            done=False
            for j,s in enumerate(parts):
                if j%2 or (done and not ALL): continue
                if ALL:
                    ns,k=re.subn(B%rx,lambda m:f"[[{nota}{sep}{m.group(1)}]]",s)
                    if k: parts[j]=ns; done=True
                    continue
                mm=re.search(B%rx,s)
                if mm:
                    w=mm.group(1)
                    parts[j]=s[:mm.start(1)]+f"[[{nota}{sep}{w}]]"+s[mm.end(1):]
                    done=True
            if done:
                l="".join(parts); lines[i]=l; linked.add(nota); added.append(nota.split("/")[-1])
    if added:
        tot+=len(added); print(f"{n}: {', '.join(added)}")
        if not DRY:
            open(p+".tmp","w").write(fm+"\n".join(lines)+tail); os.replace(p+".tmp",p)
print("total",tot)
