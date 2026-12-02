using System;
using System.Collections.Generic;
using System.Globalization;
using Parlot;
using Parlot.Fluent;
using static Parlot.Fluent.Parsers;

public static class AdvancedJsoncParser
{
    // ★ 戻り値を「単一の object?」から「object? のリスト（ReadOnlyList）」に変更
    private static readonly Parser<IReadOnlyList<object?>> JsoncList;

    static AdvancedJsoncParser()
    {
        // --- 以前のデータ型・オブジェクト・配列の定義（そのまま維持） ---
        var jsonString = OneOf(
            Terms.String(StringLiteralQuotes.Double),
            Terms.String(StringLiteralQuotes.Single)
        );

        var hexNumber = Terms.Pattern(c => Character.IsHexDigit(c))
            .And(Prefix("0x", "0X"))
            .Select(hexStr => (object)(decimal)long.Parse(hexStr, NumberStyles.HexNumber));

        var decimalNumber = Terms.Decimal().Select(x => (object)x);
        var jsonNumber = OneOf(hexNumber, decimalNumber);
        var jsonTrue = Terms.Text("true").And(Value((object)true));
        var jsonFalse = Terms.Text("false").And(Value((object)false));
        var jsonNull = Terms.Text("null").And(Value((object?)null));

        var jsonValue = Deferred<object?>();

        var jsonArray = Terms.Char('[')
            .And(ZeroOrMany(jsonValue, Terms.Char(',')))
            .AndIgnored(Terms.Char(']'))
            .Select(x => (object)x);

        var jsonKey = OneOf(jsonString, Terms.Identifier());

        var jsonProperty = jsonKey
            .AndIgnored(Terms.Char(':'))
            .And(jsonValue)
            .Select(x => new KeyValuePair<string, object?>(x.Item1, x.Item2));

        var jsonObject = Terms.Char('{')
            .And(ZeroOrMany(jsonProperty, Terms.Char(',')))
            .AndIgnored(Terms.Char('}'))
            .Select(properties =>
            {
                var dict = new Dictionary<string, object?>();
                foreach (var prop in properties) dict[prop.Key] = prop.Value;
                return (object)dict;
            });

        jsonValue.Parser = OneOf(jsonString, jsonNumber, jsonObject, jsonArray, jsonTrue, jsonFalse, jsonNull);

        // --- ここから修正 ---

        // 単一の JSONC（オブジェクトまたは配列）の定義
        var singleJsonc = OneOf(jsonObject, jsonArray);

        // ★ 拡張ポイント: 単一の JSONC が「0個以上」連続するリストとして定義
        // Parlot のコンビネータ（Termsなど）が自動的に前後の空白やコメントを処理するため、
        // 単に ZeroOrMany で囲むだけで、空白やコメント区切りでの連続に対応します。
        JsoncList = ZeroOrMany(singleJsonc);
    }

    // ★ 戻り値をリストに変更
    public static IReadOnlyList<object?> Parse(string input)
    {
        if (JsoncList.TryParse(input, out var result))
        {
            return result;
        }
        throw new ParseException("JSONC リストのパースに失敗しました。");
    }
}
