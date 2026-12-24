import Foundation
import XCTest
@testable import LyricsCore

final class FeedbackSubmissionTests: XCTestCase {
    func testPayloadMatchesIngestContract() throws {
        XCTAssertEqual(Set(FeedbackCategory.allCases.map(\.rawValue)), [
            "feature_request", "missing_lyrics", "wrong_lyrics_match", "positive",
        ])
        for category in FeedbackCategory.allCases {
            for (code, expected) in [("en", "en"), ("zh-Hans", "zh-Hans"), ("fr", "en")] {
                let data = FeedbackSubmission.buildPayload(description: "反馈", contact: "User@Example.COM",
                                                           category: category, languageCode: code)
                let payload = try JSONDecoder().decode([String: String].self, from: data)
                XCTAssertEqual(payload, [
                    "tool_name": "macos_app", "source_page": "/mac/", "page_url": "https://notchmuse.com/mac/",
                    "lang": expected, "placement": "floating", "search_state": "",
                    "feedback_type": category.rawValue, "contact_email": "user@example.com", "message": "反馈",
                ])
            }
        }
    }

    func testCleansControlsAndRetainsNonEmailContact() throws {
        for contact in ["12345678", "wx_user", "a@b.c"] {
            let data = FeedbackSubmission.buildPayload(description: "a\0\t\r\nb\u{7f}", contact: contact,
                                                       category: .featureRequest, languageCode: "en", diagnostics: "v1\nplayer")
            let payload = try JSONDecoder().decode([String: String].self, from: data)
            XCTAssertEqual(payload["message"], "a\nb\n[Contact: \(contact)]\nv1 player")
            XCTAssertEqual(payload["contact_email"], "")
        }
    }

    func testCapsFinalMessageWithoutSplittingEmoji() throws {
        let emoji = "👩‍💻"
        let data = FeedbackSubmission.buildPayload(description: String(repeating: emoji, count: 800), contact: "",
                                                   category: .positive, languageCode: "en")
        let payload = try JSONDecoder().decode([String: String].self, from: data)
        XCTAssertEqual(payload["message"], String(repeating: emoji, count: 333))
        let ascii = FeedbackSubmission.buildPayload(description: String(repeating: "a", count: 1001), contact: "",
                                                    category: .positive, languageCode: "en")
        XCTAssertEqual(try JSONDecoder().decode([String: String].self, from: ascii)["message"]?.count, 1000)
    }

    func testRequestHasRequiredHeaders() throws {
        let request = FeedbackSubmission.makeRequest(description: "Hello", contact: "", category: .positive,
                                                      languageCode: "en", appVersion: "0.9.4-preview.57")
        XCTAssertEqual(request.url?.absoluteString, "https://notchmuse.com/api/tools/feedback")
        XCTAssertEqual(request.httpMethod, "POST")
        XCTAssertEqual(request.timeoutInterval, 12)
        XCTAssertEqual(request.value(forHTTPHeaderField: "Origin"), "https://notchmuse.com")
        XCTAssertEqual(request.value(forHTTPHeaderField: "Referer"), "https://notchmuse.com/mac/")
        XCTAssertEqual(request.value(forHTTPHeaderField: "User-Agent"), "NotchMuse-macOS/0.9.4-preview.57")
        XCTAssertEqual(request.value(forHTTPHeaderField: "Content-Type"), "application/json")
        let body = try XCTUnwrap(request.httpBody)
        XCTAssertEqual(try JSONDecoder().decode([String: String].self, from: body)["message"], "Hello")
    }
}
