using System;
using System.IO;
using UnityEngine;

namespace Shield_Shot.Performance.InputComparison
{
    /// <summary>입력 비교 결과를 기기 저장 폴더에 JSON 파일로 저장한다.</summary>
    public sealed class JsonInputComparisonResultWriter
        : IInputComparisonResultWriter
    {
        private const string FolderName = "PerformanceBenchmarks";

        /// <summary>완료 시각을 파일 이름에 넣어 JSON으로 저장하고 전체 경로를 돌려준다.</summary>
        public string Write(InputComparisonResultDocument document)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            string directoryPath =
                Path.Combine(
                    Application.persistentDataPath,
                    FolderName);

            Directory.CreateDirectory(directoryPath);

            string timestamp =
                document.completedAtUtc
                    .Replace(":", string.Empty)
                    .Replace("-", string.Empty);
            string fileName =
                $"InputComparison_{timestamp}.json";
            string filePath =
                Path.Combine(directoryPath, fileName);
            string json =
                JsonUtility.ToJson(document, prettyPrint: true);

            File.WriteAllText(filePath, json);
            return filePath;
        }
    }
}
