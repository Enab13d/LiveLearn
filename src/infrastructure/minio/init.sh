#!/bin/sh

MINIO_URL=$MINIO_ENDPOINT_URL
ACCESS_KEY=$MINIO_ROOT_USER
SECRET_KEY=$MINIO_ROOT_PASSWORD

echo "Setting up MinIO Client alias..."
/usr/bin/mc alias set localminio "$MINIO_URL" "$ACCESS_KEY" "$SECRET_KEY"

echo "Creating buckets..."
# The --ignore-existing flag keeps the script idempotent if run repeatedly
/usr/bin/mc mb localminio/videos-raw --ignore-existing
/usr/bin/mc mb localminio/videos-hls --ignore-existing
/usr/bin/mc mb localminio/certificates --ignore-existing
/usr/bin/mc mb localminio/media --ignore-existing

# Course thumbnails are shown on public catalog pages, user avatars beside names: anonymous read of
# those folders only
/usr/bin/mc anonymous set download localminio/media/course-thumbnails
/usr/bin/mc anonymous set download localminio/media/user-avatars
# Uploads are private until Catalog (thumbnails) or Identity (avatars) checks and copies them; drop
# leftovers after a day.
# Replacing the bucket's rules keeps reruns from adding duplicates (the mc image has no grep).
/usr/bin/mc ilm rule rm --all --force localminio/media >/dev/null 2>&1
/usr/bin/mc ilm rule add --expire-days 1 --prefix "thumbnail-uploads/" localminio/media
/usr/bin/mc ilm rule add --expire-days 1 --prefix "avatar-uploads/" localminio/media

echo "MinIO initialization complete!"
exit 0
