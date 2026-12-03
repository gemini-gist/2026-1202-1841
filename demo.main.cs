//css_nuget EasyObject
//css_nuget Parlot
//css_inc   JsonParser.cs

using System;
using System.Collections.Generic;
using static Global.EasyObject;

class Program
{
    static void Main()
    {
        // 複数のオブジェクトや配列がコメント・改行で区切られて連なる文字列
        string multiJsoncText = @"
        // 1つ目の設定ブロック
        {
            id: 1,
            name: ""Block A""
        }

        /* 
           2つ目の設定ブロック
           途中にコメントが挟まっても大丈夫
        */
        {
            id: 2,
            values: [0x10, 0x20],
        }

        // 3つ目は配列リテラル
        [ ""extra_item1"", ""extra_item2"" ]

        // 4つ目は文字列リテラル
        ""string_item1""

        // 5つ目は空の配列リテラル
        []

        ";

        try
        {
            var results = Global.ParlotJsoncParser.ParseJsonSequence(multiJsoncText);

            Console.WriteLine($"--- パース成功 (検出数: {results.Length}個) ---");
            Echo(results); // EasyObjectのEchoで内容を表示

            for (int i = 0; i < results.Length; i++)
            {
                Console.WriteLine($"\n[インデックス {i}] 型: {results[i]?.GetType().Name}");

                if (results[i] is Dictionary<string, object?> dict)
                {
                    Console.WriteLine($"  ID: {dict["id"]}");
                    if (dict.ContainsKey("name")) Console.WriteLine($"  Name: {dict["name"]}");
                }
                else if (results[i] is List<object?> list)
                {
                    Console.WriteLine($"  要素: {string.Join(", ", list)}");
                }
                Echo(results[i]); // EasyObjectのEchoで内容を表示
            }

            // 空白だけのパーステスト（0個のリストとして安全にパースされるか）
            var emptyResult = Global.ParlotJsoncParser.ParseJsonSequence("   // コメントのみの空ファイル   ");
            Console.WriteLine($"\n空ファイルのパース結果: {emptyResult.Length}個の要素");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"エラー: {ex.Message}");
        }
    }
}
