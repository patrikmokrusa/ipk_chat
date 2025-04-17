.PHONY: all clean build publish test
all: clean build publish
	
build:
	dotnet build ipk-25-chat-src/ipk-25-chat.csproj -c Release

publish:
	dotnet publish ipk-25-chat-src/ipk-25-chat.csproj -c Release -r linux-x64 --self-contained true \
	-p:PublishSingleFile=true -o bin/publish
	mv ./bin/publish/* ./
	@mkdir -p ./Logging

clean:
	dotnet clean
	rm -rf ./ipk-25-chat
	rm -rf ./*.pdb
