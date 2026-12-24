import Foundation

public enum FeedbackCategory: String, CaseIterable {
    case featureRequest = "feature_request"
    case missingLyrics = "missing_lyrics"
    case wrongLyricsMatch = "wrong_lyrics_match"
    case positive
}

public enum FeedbackSubmission {
    public static let endpoint = URL(string: "https://notchmuse.com/api/tools/feedback")!
    public static let origin = "https://notchmuse.com"
    public static let macReferer = "https://notchmuse.com/mac/"

    public static func buildPayload(
        description: String, contact: String, category: FeedbackCategory,
        languageCode: String, diagnostics: String = ""
    ) -> Data {
        let contact = contact.trimmingCharacters(in: .whitespacesAndNewlines)
        let emailPattern = #"\A[^\s@<>(),;:"\[\]\\]+@[^\s@<>(),;:"\[\]\\]+\.[^\s@<>(),;:"\[\]\\]{2,}\z"#
        let email = contact.unicodeScalars.count <= 254
            && !contact.unicodeScalars.contains(where: isControl)
            && contact.range(of: emailPattern, options: .regularExpression) != nil
            ? contact.lowercased() : ""
        let normalized = description.replacingOccurrences(of: "\r\n", with: "\n")
            .replacingOccurrences(of: "\r", with: "\n")
        var message = String(normalized.unicodeScalars.filter { $0 == "\n" || !isControl($0) })
            .trimmingCharacters(in: .whitespacesAndNewlines)
        if email.isEmpty && !contact.isEmpty {
            message += "\n[Contact: \(singleLine(String(contact.prefix(254))))]"
        }
        let summary = singleLine(diagnostics).trimmingCharacters(in: .whitespacesAndNewlines)
        if !summary.isEmpty { message += "\n" + summary }

        // The ingest service counts code points. Stop at a full Swift Character within that budget.
        var remaining = 1000
        let limited = message.prefix { character in
            remaining -= character.unicodeScalars.count
            return remaining >= 0
        }
        let payload = [
            "tool_name": "macos_app",
            "source_page": "/mac/",
            "page_url": macReferer,
            "lang": languageCode == "zh-Hans" ? "zh-Hans" : "en",
            "placement": "floating",
            "search_state": "",
            "feedback_type": category.rawValue,
            "contact_email": email,
            "message": String(limited),
        ]
        // A dictionary of strings always encodes as JSON.
        return try! JSONEncoder().encode(payload)
    }

    public static func makeRequest(
        description: String, contact: String, category: FeedbackCategory,
        languageCode: String, appVersion: String, diagnostics: String = ""
    ) -> URLRequest {
        var request = URLRequest(url: endpoint, timeoutInterval: 12)
        request.httpMethod = "POST"
        request.setValue("application/json", forHTTPHeaderField: "Content-Type")
        request.setValue(origin, forHTTPHeaderField: "Origin")
        request.setValue(macReferer, forHTTPHeaderField: "Referer")
        let safeVersion = appVersion.range(of: #"\A[0-9A-Za-z.+-]+\z"#, options: .regularExpression) != nil
            ? appVersion : "0.9"
        request.setValue("NotchMuse-macOS/\(safeVersion)", forHTTPHeaderField: "User-Agent")
        request.httpBody = buildPayload(description: description, contact: contact, category: category,
                                        languageCode: languageCode, diagnostics: diagnostics)
        return request
    }

    private static func isControl(_ scalar: Unicode.Scalar) -> Bool {
        scalar.properties.generalCategory == .control
    }

    private static func singleLine(_ text: String) -> String {
        String(String.UnicodeScalarView(text.unicodeScalars.map { isControl($0) ? " " : $0 }))
    }
}
