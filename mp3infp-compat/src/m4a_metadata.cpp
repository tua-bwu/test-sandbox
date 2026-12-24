#include "m4a_metadata.hpp"

#include <cstdint>
#include <limits>
#include <string_view>
#include <vector>

namespace m4a {
namespace {
struct Box {
    std::size_t payload = 0;
    std::size_t end = 0;
    std::string_view type;
};

std::uint32_t be32(const unsigned char* p) {
    return (std::uint32_t(p[0]) << 24) | (std::uint32_t(p[1]) << 16) |
           (std::uint32_t(p[2]) << 8) | std::uint32_t(p[3]);
}
std::uint64_t be64(const unsigned char* p) {
    return (std::uint64_t(be32(p)) << 32) | be32(p + 4);
}

bool next_box(const unsigned char* b, std::size_t& pos,
              std::size_t limit, Box& out) {
    if (pos > limit || limit - pos < 8) return false;
    const std::size_t start = pos;
    std::uint64_t length = be32(b + start);
    out.type = std::string_view(reinterpret_cast<const char*>(b + start + 4), 4);
    std::size_t header = 8;
    if (length == 1) {
        if (limit - start < 16) return false;
        length = be64(b + start + 8);
        header = 16;
    } else if (length == 0) {
        length = limit - start;
    }
    if (length < header || length > limit - start ||
        length > std::numeric_limits<std::size_t>::max()) return false;
    out.payload = start + header;
    out.end = start + static_cast<std::size_t>(length);
    pos = out.end;
    return true;
}

void append_utf8(std::string& out, std::uint32_t cp) {
    if (cp <= 0x7f) out.push_back(static_cast<char>(cp));
    else if (cp <= 0x7ff) {
        out.push_back(char(0xc0 | (cp >> 6)));
        out.push_back(char(0x80 | (cp & 0x3f)));
    } else if (cp <= 0xffff) {
        out.push_back(char(0xe0 | (cp >> 12)));
        out.push_back(char(0x80 | ((cp >> 6) & 0x3f)));
        out.push_back(char(0x80 | (cp & 0x3f)));
    } else {
        out.push_back(char(0xf0 | (cp >> 18)));
        out.push_back(char(0x80 | ((cp >> 12) & 0x3f)));
        out.push_back(char(0x80 | ((cp >> 6) & 0x3f)));
        out.push_back(char(0x80 | (cp & 0x3f)));
    }
}

std::string decode_utf16be(const unsigned char* p, std::size_t n) {
    std::string out;
    if (n & 1) return out;
    for (std::size_t i = 0; i < n; i += 2) {
        std::uint32_t cp = (std::uint32_t(p[i]) << 8) | p[i + 1];
        if (cp >= 0xd800 && cp <= 0xdbff && i + 3 < n) {
            const std::uint32_t low = (std::uint32_t(p[i + 2]) << 8) | p[i + 3];
            if (low >= 0xdc00 && low <= 0xdfff) {
                cp = 0x10000 + ((cp - 0xd800) << 10) + (low - 0xdc00);
                i += 2;
            } else return {};
        } else if (cp >= 0xdc00 && cp <= 0xdfff) return {};
        append_utf8(out, cp);
    }
    return out;
}

std::string tag_name(std::string_view atom) {
    if (atom == std::string_view("\xa9nam", 4)) return "title";
    if (atom == std::string_view("\xa9ART", 4)) return "artist";
    if (atom == std::string_view("\xa9alb", 4)) return "album";
    if (atom == "aART") return "album_artist";
    if (atom == std::string_view("\xa9day", 4)) return "date";
    if (atom == std::string_view("\xa9gen", 4)) return "genre";
    if (atom == std::string_view("\xa9cmt", 4)) return "comment";
    if (atom == std::string_view("\xa9wrt", 4)) return "composer";
    if (atom == "trkn") return "track";
    if (atom == "disk") return "disc";
    return {};
}

bool parse_data(const unsigned char* b, const Box& item, std::string_view name,
                std::string& value) {
    std::size_t p = item.payload;
    while (p < item.end) {
        Box child;
        if (!next_box(b, p, item.end, child)) return false;
        if (child.type != "data") continue;
        if (child.end - child.payload < 8) return false;
        const std::uint32_t kind = be32(b + child.payload) & 0x00ffffff;
        const unsigned char* data = b + child.payload + 8;
        const std::size_t n = child.end - child.payload - 8;
        if (name == "track" || name == "disc") {
            if (n < 6) return false;
            const unsigned number = (unsigned(data[2]) << 8) | data[3];
            const unsigned total = (unsigned(data[4]) << 8) | data[5];
            if (number) value = std::to_string(number);
            if (total) value += "/" + std::to_string(total);
        } else if (kind == 1) {
            value.assign(reinterpret_cast<const char*>(data), n);
        } else if (kind == 2) {
            value = decode_utf16be(data, n);
        } else if (kind == 0) {
            // Legacy/unspecified iTunes text payload; preserve bytes as UTF-8.
            value.assign(reinterpret_cast<const char*>(data), n);
        } else {
            return true; // Valid non-text value; not exposed as a string.
        }
        return true;
    }
    return true;
}

bool walk(const unsigned char* b, std::size_t begin, std::size_t end,
          Tags& tags, unsigned depth) {
    if (depth > 16) return false;
    std::size_t p = begin;
    while (p < end) {
        Box box;
        if (!next_box(b, p, end, box)) return false;
        if (box.type == "ilst") {
            std::size_t q = box.payload;
            while (q < box.end) {
                Box item;
                if (!next_box(b, q, box.end, item)) return false;
                const std::string key = tag_name(item.type);
                if (!key.empty()) {
                    std::string value;
                    if (!parse_data(b, item, key, value)) return false;
                    if (!value.empty()) tags[key] = value;
                }
            }
        } else if (box.type == "meta") {
            // meta is a FullBox: version (1) + flags (3) precede child boxes.
            if (box.end - box.payload < 4) return false;
            if (!walk(b, box.payload + 4, box.end, tags, depth + 1)) return false;
        } else if (box.type == "moov" || box.type == "udta" ||
                   box.type == "trak" || box.type == "mdia" ||
                   box.type == "minf" || box.type == "ilst") {
            if (!walk(b, box.payload, box.end, tags, depth + 1)) return false;
        }
    }
    return true;
}
} // namespace

bool parse_metadata(const unsigned char* bytes, std::size_t size, Tags& out) {
    out.clear();
    if (!bytes || size < 8) return false;
    return walk(bytes, 0, size, out, 0);
}
} // namespace m4a
