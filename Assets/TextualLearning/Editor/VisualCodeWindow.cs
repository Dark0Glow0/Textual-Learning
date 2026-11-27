using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Globalization;
using System.Collections.Generic;
using UnityEngine.Profiling;

public class VisualCodeWindow : EditorWindow
{
    private Label result;
    private ScriptGraphAsset graphAsset;

    private const string Blue = "#569CD6";    // Using, public, class, void, true/false
    private const string Teal = "#4EC9B0";    // Nombres de tipos: UnityEngine, MonoBehaviour, Debug
    private const string Yellow = "#DCDCAA";  // Métodos: Update, Log
    private const string Orange = "#CE9178";  // Textos entre comillas
    private const string Green = "#B5CEA8";   // Números
        

    [MenuItem("Window/Textual Learning/Textual Window")] // Creamos la ruta que tendra la ventana
    static void ShowWindow() //Creamos la ventana
    {
        VisualCodeWindow ventana = GetWindow<VisualCodeWindow>(); // Le devolvemos la ventana que abre para guardarla como una variable
        ventana.titleContent = new GUIContent("C# Textual"); // Le asignamos nombre a la ventana
    }

    private void CreateGUI() // Aquí trabajamos sobre la ventana
    {
        ObjectField graph = new ObjectField("Graph"); // Creamos un campo de interfaz que acepte un objeto dentro de la ventana
        graph.objectType = typeof(ScriptGraphAsset); // Aquí decimos que la variable tiene que ser de tipo ScriptGraphAsset que es un grafro

        // Con esto le dejamos un recado para que cuando lo cambie ejecute la accion dada
        graph.RegisterValueChangedCallback(evt => {graphAsset = evt.newValue as ScriptGraphAsset; ReadGraph(graphAsset);});
        graph.SetValueWithoutNotify(graphAsset);
        graph.style.marginTop = 7;
        graph.style.marginLeft = 3;
        graph.style.marginRight = 3;
        rootVisualElement.Add(graph); // Y lo añadimos a nuestra ventana

        // Aqui agarramos nuestra variable result y le damos el estilo que tendra en la ventana y por ultimo lo añadimos
        result = new Label();
        result.style.whiteSpace = WhiteSpace.Pre;
        result.style.backgroundColor = new StyleColor(new Color32(30, 30, 30, 255));
        result.style.color = new StyleColor (new Color32(220, 220, 220, 255));
        result.style.marginTop = 2;
        result.style.paddingTop = 15;
        result.style.paddingBottom = 15;
        result.style.paddingLeft = 10;
        result.style.paddingRight = 10;
        result.style.borderTopLeftRadius = 6;
        result.style.borderTopRightRadius = 6;
        result.style.borderBottomLeftRadius = 6;
        result.style.borderBottomRightRadius = 6;
        result.enableRichText = true;
        rootVisualElement.Add(result);

        // Gracias a Execute actualizamos constantemente el metodo de ReadGraph para actualizar la ventana de nodos cada medio segundo
        rootVisualElement.schedule.Execute(() => ReadGraph(graphAsset)).Every(500);
    }

    private void ReadGraph(ScriptGraphAsset graphAsset) // Creamos el método que lee los nodos
    {
        string graphName = "";
        if (graphAsset == null) // Preguntamos si graphAsset es nulo
        {
            result.text = string.Empty; // Vaciamos result dejándolo sin texto
            result.style.display = DisplayStyle.None; // Quitamos la ventana donde se muestra el código
            return; // Y retornamos
        }

        graphName = graphAsset.name; // Le damos el valor del nombre del grafo 

        string startMetodo = "";
        List<IUnit> eventList = new List<IUnit>(); // Lista donde guardarán los nodos de eventos que estén en el grafo

        foreach (var graphs in graphAsset.graph.units) // Con graphAsset.graph.units leemos los nodos
        {
            if (graphs is Start || graphs is Update) // Solo nos quedamos con los eventos de Start y Update
            {
                eventList.Add(graphs);
            }
        }


        foreach (var evenName in eventList) // Recorremos cada evento y se arma su método
        {
            string conection = "";
            IUnit current = evenName;
            int safety = 0; // Límite de seguridad para no crear un ciclo interminable

            while (current != null && safety < 100) // Creamos un ciclo que recorrerá las conexiones de los nodos
            {
                safety++;


                if (current is InvokeMember invoke) // Preguntamos si el nodo llama a un método (por ejemplo Debug.Log)
                {
                    string value = Paint("null", Blue); // Valor por defecto si es que no existe nada conectado

                    foreach (var data in graphAsset.graph.valueConnections) // Busca las conexiones de valor del grafo
                    {
                        // nos quedamos con el que llega a este nodo leyendo su literal
                        if (data.destination.unit == invoke && data.source.unit is Literal literal) 
                        {
                            // Texto: entre comillas | booleano: minúscula | número: sin comillas

                            if (literal.type == typeof(string))
                            {
                                value = Paint("\"" + literal.value + "\"", Orange);
                            }
                            else if (literal.type == typeof(bool))
                            {
                                value = Paint(Convert.ToString(literal.value, CultureInfo.InvariantCulture).ToLower(), Blue);
                            }
                            else
                            {
                                value = Paint(Convert.ToString(literal.value, CultureInfo.InvariantCulture), Green);
                            }
                        }
                    }

                    // Arma la línea de código: Tipo.Método(valor); y la suma a las anteriores
                    conection += "        " + Paint(invoke.member.targetType.Name, Teal) + "." + Paint(invoke.member.name, Yellow) + "(" + value + ");\n"; 
                }

                IUnit next = null; // Si no hay siguiente nodo, queda en null y el while termina

                foreach (var flow in graphAsset.graph.controlConnections) // Busca el cable de flujo que sale del nodo actual
                {
                    if (flow.source.unit == current) // Pregunta si este cable sale del nodo actual
                    {
                        next = flow.destination.unit; // El destino del cable es el siguiente nodo
                    }
                }
                current = next; // Avanza al siguiente nodo
            }

            startMetodo += "    " +
                Paint("void", Blue) +
                " " +
                Paint(evenName.GetType().Name, Yellow) +
                "()\n" +
                "    {\n" +
                conection +
                "    }\n"; // Arma el método completo del evento: void Start() { líneas }

        }

        result.text = 
            Paint("using", Blue) +
            " " +
            Paint("UnityEngine",Teal) +
            ";\n" + 
            "\n" +
            Paint("public", Blue) +
            " " +
            Paint("class", Blue) +
            " "+ 
            Paint(graphName, Teal) +
            " : " + 
            Paint("MonoBehaviour", Teal) +
            "\n" + 
            "{\n" +
            startMetodo +
            "}"; // Une todas las piezas en el texto de la clase completa

        result.style.display = DisplayStyle.Flex; // Muestra el cuadro de código
    }

    private string Paint(string text, string hex) // envuelve el texto en una etiqueta de color para que el Label lo pinte
    {
        return "<color=" + hex + ">" + text + "</color>";
    }
}
