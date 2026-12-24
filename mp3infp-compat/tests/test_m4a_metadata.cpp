#include "m4a_metadata.hpp"

#include <cassert>
#include <cstdint>
#include <string>
#include <vector>

namespace {
using Bytes = std::vector<unsigned char>;
void u32(Bytes& b, std::uint32_t v) {
    b.push_back(static_cast<unsigned char>(v >> 24));
    b.push_back(static_cast<unsigned char>(v >> 16));
    b.push_back(static_cast<unsigned char>(v >> 8));
    b.push_back(static_cast<unsigned char>(v));
}
Bytes box(const std::string& type, const Bytes& payload) {
    Bytes out;
    u32(out, static_cast<std::uint32_t>(payload.size() + 8));
    out.insert(out.end(), type.begin(), type.end());
    out.insert(out.end(), payload.begin(), payload.end());
    return out;
}
void append(Bytes& a, const Bytes& b) { a.insert(a.end(), b.begin(), b.end()); }
Bytes data_text(const std::string& text) {
    Bytes p;
    u32(p, 1); // UTF-8 data type
    u32(p, 0); // locale
    p.insert(p.end(), text.begin(), text.end());
    return box("data", p);
}
Bytes item(const std::string& atom, const Bytes& data) {
    return box(atom, data);
}
}

int main() {
    Bytes ilst;
    append(ilst, item(std::string("\xa9nam", 4), data_text("Example title")));
    append(ilst, item("aART", data_text("Example album artist")));

    Bytes trackPayload;
    u32(trackPayload, 0); // data type
    u32(trackPayload, 0); // locale
    trackPayload.insert(trackPayload.end(), {0, 0, 0, 7, 0, 12, 0, 0});
    append(ilst, item("trkn", box("data", trackPayload)));

    Bytes metaPayload = {0, 0, 0, 0}; // FullBox version + flags
    append(metaPayload, box("hdlr", Bytes{}));
    append(metaPayload, box("ilst", ilst));
    const Bytes file = box("moov", box("udta", box("meta", metaPayload)));

    m4a::Tags tags;
    assert(m4a::parse_metadata(file.data(), file.size(), tags));
    assert(tags["title"] == "Example title");
    assert(tags["album_artist"] == "Example album artist");
    assert(tags["track"] == "7/12");

    const Bytes malformed = {0, 0, 0, 4, 'm', 'o', 'o', 'v'};
    assert(!m4a::parse_metadata(malformed.data(), malformed.size(), tags));
    return 0;
}
