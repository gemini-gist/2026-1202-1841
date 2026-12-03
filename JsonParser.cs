namespace Global;

using Parlot;
using Parlot.Fluent;
using System.Collections.Generic;
using System.Globalization;
using static Parlot.Fluent.Parsers;

public static class ParlotJsoncParser
{
    private static readonly Parser<object?> Jsonc;
    private static readonly Parser<IReadOnlyList<object?>> JsoncList;
    private static readonly Parser<TextSpan> CommentAndWhiteSpace;

    static ParlotJsoncParser()
    {
        // 空白・改行・単一行コメント(//)・複数行コメント(/* */)をまとめてスキップするパーサ
        CommentAndWhiteSpace = Capture(
            ZeroOrMany(
                OneOf(
                    Literals.WhiteSpace(includeNewLines: true),
                    Literals.Comments("//"),
                    Literals.Comments("/*", "*/")
                )
            )
        );

        // 1. 文字列（ダブルクオート・シングルクオート両対応）
        var jsonString = OneOf(
            Terms.String(StringLiteralQuotes.Double),
            Terms.String(StringLiteralQuotes.Single)
        ).Then(span => span.ToString());

        // 2. 16進数リテラル
        var hexNumber = Terms.Text("0x", caseInsensitive: true)
            .SkipAnd(Literals.Pattern(c => Character.IsHexDigit(c)))
            .Then<object?>(hexSpan =>
            {
                long val = long.Parse(hexSpan.ToString(), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                return (decimal)val;
            });

        // 3. 10進数（decimal）およびリテラル値
        var decimalNumber = Terms.Decimal().Then<object?>(x => x);
        var jsonNumber = OneOf(hexNumber, decimalNumber);

        var jsonTrue = Terms.Text("true").Then<object?>(_ => true);
        var jsonFalse = Terms.Text("false").Then<object?>(_ => false);
        var jsonNull = Terms.Text("null").Then<object?>(_ => null);

        // 再帰的な定義
        var jsonValue = Deferred<object?>();

        var comma = Terms.Char(',');

        // 4. 配列（末尾カンマ許容）
        var jsonArray = Terms.Char('[')
            .SkipAnd(Separated(comma, jsonValue))
            .AndSkip(ZeroOrOne(comma))
            .AndSkip(Terms.Char(']'))
            .Then<object?>(x => x);

        // 5. オブジェクトのキー（クオートあり文字列、またはクオートなし識別子）
        var jsonKey = OneOf(
            jsonString,
            Terms.Identifier().Then(span => span.ToString())
        );

        // 6. オブジェクトのプロパティと本体（末尾カンマ許容）
        var jsonProperty = jsonKey
            .AndSkip(Terms.Char(':'))
            .And(jsonValue)
            .Then(x => new KeyValuePair<string, object?>(x.Item1, x.Item2));

        var jsonObject = Terms.Char('{')
            .SkipAnd(Separated(comma, jsonProperty))
            .AndSkip(ZeroOrOne(comma))
            .AndSkip(Terms.Char('}'))
            .Then<object?>(properties =>
            {
                var dict = new Dictionary<string, object?>();
                foreach (var prop in properties)
                {
                    dict[prop.Key] = prop.Value;
                }
                return dict;
            });

        // 再帰のバインド
        jsonValue.Parser = OneOf(jsonString, jsonNumber, jsonObject, jsonArray, jsonTrue, jsonFalse, jsonNull);

#if false
        // 7. エントリポイント（0個以上の JSONC ブロック + ファイル末尾の空白・コメントを消費して Eof）
        var singleJsonc = OneOf(jsonObject, jsonArray);
        JsoncList = ZeroOrMany(singleJsonc)
            .AndSkip(CommentAndWhiteSpace)
            .Eof();
#else
        // 7. エントリポイント
        Jsonc = jsonValue
            .AndSkip(CommentAndWhiteSpace)
            .Eof();
        // 「JSON値 + 任意のカンマ（0個以上）」の繰り返しとすることで、
        // 空白・コメント区切り、カンマ区切り、末尾カンマ、それらの混在をすべて許容する
        JsoncList = ZeroOrMany(jsonValue.AndSkip(ZeroOrOne(comma)))
            .AndSkip(CommentAndWhiteSpace)
            .Eof();
#endif
    }

    public static object? ParseJson(string input)
    {
        var context = new ParseContext(new Scanner(input))
        {
            WhiteSpaceParser = CommentAndWhiteSpace
        };

        if (Jsonc.TryParse(context, out var result))
        {
            return result;
        }
        throw new ParseException($"JSONC 値のパースに失敗しました。(位置: {context.Scanner.Cursor.Position})");
    }
    public static object?[] ParseJsonSequence(string input)
    {
        var context = new ParseContext(new Scanner(input))
        {
            WhiteSpaceParser = CommentAndWhiteSpace
        };

        if (JsoncList.TryParse(context, out var result) && result is not null)
        {
            var list = new List<object?>(result);
            return list.ToArray();
        }
        throw new ParseException($"JSONC リストのパースに失敗しました。(位置: {context.Scanner.Cursor.Position})");
    }
}
