# Batch 2 第六歌词源只读调研

## 候选与授权

| 候选 | 可验证能力 | 结论 |
|---|---|---|
| Musixmatch 官方 API | 有公开接口文档。同步字幕匹配支持曲目、歌手、参考时长和 ISRC。 | 优先询问可授权试用。需要确认日区和东南亚同步歌词覆盖、桌面端展示、离线评测缓存、署名及请求限制。 |
| Syncpower / プチリリ | 厂商公开提供日本语同步歌词数据及面向合作方的 API，并说明同曲不同录音可能造成时轴偏差。 | 日区优先评估，尤其动漫、TV Size 和日语独立发行。希望取得录音 ID、版本字段与授权试用凭据。 |
| Spotify Web API | 公开曲目接口提供市场可用性、时长与 ISRC。 | 可作为录音元数据参考。公开文档中未找到可用的歌词端点，暂不计作第六源。 |

- Musixmatch [官方 SDK 和使用条件入口](https://github.com/musixmatch/musixmatch-sdk) · [同步字幕匹配接口](https://www.postman.com/musixmatch-dev/musixmatch-apis/request/pfer6zd/matcher-subtitle-get)
- Syncpower [官方产品与 API](https://syncpower.jp/ja) · [プチリリ同步歌词说明](https://petitlyrics.com/contents/help)
- Spotify [公开 API 参考](https://developer.spotify.com/documentation/web-api/reference) · [曲目接口](https://developer.spotify.com/documentation/web-api/reference/get-track)

## 决策口径

按语种从原始元数据对照中抽取五源确认漏搜的录音，同时抽取五源命中和守卫对照。授权试用时分别统计正确录音同步命中、独家增量、过短或错语种歌词和守卫异常。LRCMux 底层内容来自同一个候选服务时，应按上游去重。

优先看确定的五源漏搜和确认错语种。播放器脏标题、已有相容候选和响应缺失分别保留原归因。公开接口说明可以支持可行性筛选。按地区曲库覆盖、额度和存储许可仍需用正式授权和试用结果确认。
